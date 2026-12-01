// OWNER: MANAGEMENT component - Game Management
// =====================================================================
// MIDDLE LAYER - clsGameCollection   (MANAGEMENT component: Game Management)
// A list of games plus the actions that change the Games table.
// Method names follow the System Specification:
//   FilterUpcoming / FilterByOrganiser - LIST and FILTER
//   Add / Update / Delete               - ADD, EDIT, DELETE
//   Publish / Cancel / Complete         - status changes
// Every action takes the signed-in player's ID (actorId) and checks the
// rules in clsGame first - the server never trusts the browser.
// Actions return "" on success or an error message.
// =====================================================================

using SquadUp.Web.Data;

namespace SquadUp.Web.Models
{
    public class clsGameCollection
    {
        public List<clsGame> GameList { get; private set; } = new List<clsGame>();
        public clsGame ThisGame { get; set; } = new clsGame();

        public int Count
        {
            get { return GameList.Count; }
        }

        // ---------- LIST + FILTER ----------
        // Future Open games. Blank values mean "any".
        // onDate is a campus-local date; it is turned into a UTC range for SQL.
        public void FilterUpcoming(string sport, string skillLevel, DateTime? onDate, string search)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@Sport", sport ?? "");
            db.AddParameter("@SkillLevel", skillLevel ?? "");
            if (onDate.HasValue)
            {
                DateTime fromLocal = DateTime.SpecifyKind(onDate.Value.Date, DateTimeKind.Local);
                db.AddParameter("@FromUtc", fromLocal.ToUniversalTime());
                db.AddParameter("@ToUtc", fromLocal.AddDays(1).ToUniversalTime());
            }
            else
            {
                db.AddParameter("@FromUtc", DBNull.Value);
                db.AddParameter("@ToUtc", DBNull.Value);
            }
            db.AddParameter("@Search", (search ?? "").Trim());
            db.Execute("sproc_Games_FilterUpcoming");
            PopulateList(db);
        }

        // Every game one organiser hosts
        public void FilterByOrganiser(int organiserId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@OrganiserID", organiserId);
            db.Execute("sproc_Games_FilterByOrganiser");
            PopulateList(db);
        }

        // ---------- ADD ----------
        // Saves ThisGame as a Draft and returns the new GameID
        public int Add()
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@OrganiserID", ThisGame.OrganiserID);
            AddDetailParameters(db);
            return db.ExecuteScalar("sproc_Games_Insert");
        }

        // ---------- EDIT / UPDATE ----------
        public string Update(int actorId)
        {
            clsGame current = new clsGame();
            current.Find(ThisGame.GameID);

            string error = current.ValidEdit(actorId, ThisGame.Capacity);
            if (error != "")
            {
                return error;
            }
            // Moving an Open game must not double-book anyone who already joined
            if (current.Status == "Open" && CountParticipantOverlaps(ThisGame.GameID, ThisGame.StartAt, ThisGame.EndAt) > 0)
            {
                return "That new time overlaps another game one of your players has already joined.";
            }

            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", ThisGame.GameID);
            AddDetailParameters(db);
            db.Execute("sproc_Games_Update");
            return "";
        }

        // ---------- DELETE ----------
        // Only an unused Draft can be deleted; anything else is cancelled instead
        public string Delete(int gameId, int actorId)
        {
            clsGame game = new clsGame();
            game.Find(gameId);
            string error = game.ValidDelete(actorId);
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            if (db.ExecuteScalar("sproc_Games_Delete") == 0)
            {
                return "Only unused Draft games can be deleted. Cancel the game instead to keep its history.";
            }
            return "";
        }

        // ---------- PUBLISH (Draft -> Open) ----------
        public string Publish(int gameId, int actorId)
        {
            clsGame game = new clsGame();
            game.Find(gameId);
            string error = game.ValidPublish(actorId);
            if (error != "")
            {
                return error;
            }
            // Publishing reserves the organiser a place, so they must be free at that time
            if (CountOrganiserOverlaps(gameId) > 0)
            {
                return "You already have a confirmed game at this time.";
            }

            // Status change + organiser's registration happen in ONE transaction (see the procedure)
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            if (db.ExecuteScalar("sproc_Games_Publish") == 0)
            {
                return "This game could not be published. Refresh the page and try again.";
            }
            return "";
        }

        // ---------- CANCEL ----------
        public string Cancel(int gameId, int actorId)
        {
            clsGame game = new clsGame();
            game.Find(gameId);
            string error = game.ValidCancel(actorId);
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.Execute("sproc_Games_Cancel");
            return "";
        }

        // ---------- COMPLETE ----------
        public string Complete(int gameId, int actorId)
        {
            clsGame game = new clsGame();
            game.Find(gameId);
            string error = game.ValidComplete(actorId);
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.Execute("sproc_Games_Complete");
            return "";
        }

        // ---------- helpers ----------
        private int CountOrganiserOverlaps(int gameId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            return db.ExecuteScalar("sproc_Games_CountOrganiserOverlaps");
        }

        private int CountParticipantOverlaps(int gameId, DateTime startAtUtc, DateTime endAtUtc)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.AddParameter("@StartAt", startAtUtc);
            db.AddParameter("@EndAt", endAtUtc);
            return db.ExecuteScalar("sproc_Games_CountParticipantOverlaps");
        }

        private void AddDetailParameters(clsDataConnection db)
        {
            db.AddParameter("@Title", ThisGame.Title.Trim());
            db.AddParameter("@Sport", ThisGame.Sport);
            db.AddParameter("@Venue", ThisGame.Venue.Trim());
            db.AddParameter("@StartAt", ThisGame.StartAt);     // UTC
            db.AddParameter("@EndAt", ThisGame.EndAt);         // UTC
            db.AddParameter("@SkillLevel", ThisGame.SkillLevel);
            db.AddParameter("@Capacity", ThisGame.Capacity);
        }

        private void PopulateList(clsDataConnection db)
        {
            GameList = new List<clsGame>();
            foreach (System.Data.DataRow row in db.DataTable.Rows)
            {
                clsGame game = new clsGame();
                game.Load(row);
                GameList.Add(game);
            }
        }
    }
}
