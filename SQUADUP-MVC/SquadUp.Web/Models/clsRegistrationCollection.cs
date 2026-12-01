// OWNER: REGISTRATION component - Game Registrations
// =====================================================================
// MIDDLE LAYER - clsRegistrationCollection   (REGISTRATION component: Game Registrations)
// Method names follow the System Specification:
//   FilterByPlayer / FilterByGame - LIST (My Games, participant lists)
//   Add     - ADD a new place in a game
//   Rejoin  - re-confirm a place you left earlier (same row is re-used)
//   Cancel  - leave a game (status -> Cancelled, history kept = the "delete")
//   Update  - change a registration's status
//   RecordAttendance - EDIT by the organiser after the game ends
// Actions return "" on success or an error message.
// =====================================================================

using SquadUp.Web.Data;

namespace SquadUp.Web.Models
{
    public class clsRegistrationCollection
    {
        public List<clsRegistration> RegistrationList { get; private set; } = new List<clsRegistration>();

        public int Count
        {
            get { return RegistrationList.Count; }
        }

        // ---------- LIST ----------
        public void FilterByPlayer(int playerId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", playerId);
            db.Execute("sproc_Registrations_FilterByPlayer");
            PopulateList(db);
        }

        public void FilterByGame(int gameId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.Execute("sproc_Registrations_FilterByGame");
            PopulateList(db);
        }

        // ---------- ADD / REJOIN ----------
        // Add = join a game for the first time. If the player left the game
        // earlier, Add hands over to Rejoin so the same row is re-used.
        public string Add(int gameId, int playerId)
        {
            clsRegistration existing = new clsRegistration();
            if (existing.Find(gameId, playerId) && existing.Status == "Cancelled")
            {
                return Rejoin(gameId, playerId);
            }
            return TakePlace(gameId, playerId);
        }

        // Rejoin = confirm again after leaving (same checks as joining)
        public string Rejoin(int gameId, int playerId)
        {
            return TakePlace(gameId, playerId);
        }

        // Shared by Add and Rejoin: checks every rule, then takes the place
        private string TakePlace(int gameId, int playerId)
        {
            // The player must still be active (Admin component's class)
            clsPlayer player = new clsPlayer();
            bool playerActive = player.Find(playerId) && player.IsActive;

            // The game must exist and be open (Management component's class)
            clsGame game = new clsGame();
            game.Find(gameId);

            clsRegistration existing = new clsRegistration();
            string currentStatus = existing.Find(gameId, playerId) ? existing.Status : "";

            bool hasOverlap = game.GameID != 0 && CountOverlaps(playerId, game.StartAt, game.EndAt, gameId) > 0;

            // Business rules (unit tested in tstRegistration)
            string error = clsRegistration.ValidJoin(game, playerActive, currentStatus, hasOverlap);
            if (error != "")
            {
                return error;
            }

            // The stored procedure checks everything AGAIN while the game row is locked,
            // so two people cannot take the last place at the same moment.
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.AddParameter("@PlayerID", playerId);
            int result = db.ExecuteScalar("sproc_Registrations_Join");
            switch (result)
            {
                case 1: return "";
                case -1: return "Sorry - the last place was just taken.";
                case -3: return "Your account is not active.";
                case -4: return "This overlaps a game you have already joined.";
                case -5: return "You have already joined this game.";
                default: return "This game is no longer open for joining.";
            }
        }

        // ---------- CANCEL (leave a game) ----------
        public string Cancel(int gameId, int playerId)
        {
            clsGame game = new clsGame();
            game.Find(gameId);

            clsRegistration existing = new clsRegistration();
            string currentStatus = existing.Find(gameId, playerId) ? existing.Status : "";

            string error = clsRegistration.ValidLeave(game, playerId, currentStatus);
            if (error != "")
            {
                return error;
            }

            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.AddParameter("@PlayerID", playerId);
            db.Execute("sproc_Registrations_Leave");
            return "";
        }

        // ---------- ATTENDANCE ----------
        public string RecordAttendance(int gameId, int targetPlayerId, string status, int actorId)
        {
            clsGame game = new clsGame();
            game.Find(gameId);

            clsRegistration registration = new clsRegistration();
            string targetStatus = registration.Find(gameId, targetPlayerId) ? registration.Status : "";

            // Organiser only, after the end, active place, valid status (unit tested)
            string error = clsRegistration.ValidRecordAttendance(game, actorId, targetStatus, status);
            if (error != "")
            {
                return error;
            }

            Update(gameId, targetPlayerId, status);
            return "";
        }

        // ---------- UPDATE ----------
        // Writes a new status for one registration. Callers check the rules first
        // (RecordAttendance does this for the organiser).
        public void Update(int gameId, int playerId, string status)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.AddParameter("@PlayerID", playerId);
            db.AddParameter("@Status", status);
            db.Execute("sproc_Registrations_UpdateStatus");
        }

        // How many of the player's other confirmed games overlap this time slot
        public int CountOverlaps(int playerId, DateTime startAt, DateTime endAt, int excludeGameId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", playerId);
            db.AddParameter("@StartAt", startAt);
            db.AddParameter("@EndAt", endAt);
            db.AddParameter("@ExcludeGameID", excludeGameId);
            return db.ExecuteScalar("sproc_Registrations_CountOverlaps");
        }

        private void PopulateList(clsDataConnection db)
        {
            RegistrationList = new List<clsRegistration>();
            foreach (System.Data.DataRow row in db.DataTable.Rows)
            {
                clsRegistration registration = new clsRegistration();
                registration.Load(row);
                RegistrationList.Add(registration);
            }
        }
    }
}
