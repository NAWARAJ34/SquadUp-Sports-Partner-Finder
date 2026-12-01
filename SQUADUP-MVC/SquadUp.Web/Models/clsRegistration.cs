// OWNER: REGISTRATION component - Game Registrations
// =====================================================================
// MIDDLE LAYER - clsRegistration   (REGISTRATION component: Game Registrations)
// One player's place in one game. Properties match the Registrations
// table plus read-only game/player details from vw_Registrations.
// The static Valid... methods hold the joining rules and need no
// database, so they are unit tested (see the separate SquadUp.Tests download)
// =====================================================================

using System.Data;
using SquadUp.Web.Data;

namespace SquadUp.Web.Models
{
    public class clsRegistration
    {
        // All statuses a registration can have (agreed team list in clsLists)
        public static readonly string[] Statuses = clsLists.RegistrationStatuses;
        // Statuses an organiser may record after a game
        public static readonly string[] AttendanceStatuses = { "Confirmed", "Attended", "NoShow" };

        // ---------- Properties (table columns) ----------
        public int RegistrationID { get; set; }
        public int GameID { get; set; }
        public int PlayerID { get; set; }
        public DateTime JoinedAt { get; set; }     // UTC
        public string Status { get; set; } = "";

        // ---------- Extra read-only information ----------
        public string PlayerName { get; set; } = "";
        public string GameTitle { get; set; } = "";
        public string Sport { get; set; } = "";
        public string Venue { get; set; } = "";
        public DateTime StartAt { get; set; }      // UTC (from the Games table)
        public DateTime EndAt { get; set; }        // UTC

        // Campus local times for display
        public DateTime StartLocal
        {
            get { return DateTime.SpecifyKind(StartAt, DateTimeKind.Utc).ToLocalTime(); }
        }

        public DateTime JoinedLocal
        {
            get { return DateTime.SpecifyKind(JoinedAt, DateTimeKind.Utc).ToLocalTime(); }
        }

        // True while the game is still to come and this place is confirmed
        public bool IsUpcoming
        {
            get { return Status == "Confirmed" && GameStatus == "Open" && StartAt > DateTime.UtcNow; }
        }
        public string GameStatus { get; set; } = "";
        public int OrganiserID { get; set; }

        // ---------- FIND ----------
        public bool Find(int gameId, int playerId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.AddParameter("@PlayerID", playerId);
            db.Execute("sproc_Registrations_FilterByGameAndPlayer");
            if (db.Count == 1)
            {
                Load(db.DataTable.Rows[0]);
                return true;
            }
            return false;
        }

        public void Load(DataRow row)
        {
            RegistrationID = RowReader.Number(row, "RegistrationID");
            GameID = RowReader.Number(row, "GameID");
            PlayerID = RowReader.Number(row, "PlayerID");
            JoinedAt = RowReader.Date(row, "JoinedAt");
            Status = RowReader.Text(row, "Status");
            PlayerName = RowReader.Text(row, "PlayerName");
            GameTitle = RowReader.Text(row, "GameTitle");
            Sport = RowReader.Text(row, "Sport");
            Venue = RowReader.Text(row, "Venue");
            StartAt = RowReader.Date(row, "StartAt");
            EndAt = RowReader.Date(row, "EndAt");
            GameStatus = RowReader.Text(row, "GameStatus");
            OrganiserID = RowReader.Number(row, "OrganiserID");
        }

        // ---------- VALIDATION ----------
        // Checks the three values that make up a registration, exactly as they
        // arrive from a form (as text). Returns "" when everything is valid.
        //   GameID / PlayerID : whole numbers from 1 to 2,147,483,647
        //   Status            : Confirmed, Cancelled, Attended or NoShow
        public string Valid(string gameId, string playerId, string status)
        {
            string error = "";

            if (!int.TryParse(gameId, out int game))
            {
                error += "The game ID must be a whole number. ";
            }
            else if (game < 1)
            {
                error += "The game ID must be 1 or more. ";
            }

            if (!int.TryParse(playerId, out int player))
            {
                error += "The player ID must be a whole number. ";
            }
            else if (player < 1)
            {
                error += "The player ID must be 1 or more. ";
            }

            if (!Statuses.Contains(status ?? ""))
            {
                error += "The status must be Confirmed, Cancelled, Attended or NoShow. ";
            }

            return error;
        }

        // ---------- BUSINESS RULES ----------

        // Two time slots overlap when one starts before the other ends.
        // Back-to-back games (one ends exactly when the next starts) do NOT overlap.
        public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        {
            return startA < endB && endA > startB;
        }

        // Can this player join (or rejoin) this game?
        //   playerActive  = the player's account is active
        //   currentStatus = their existing registration for the game ("" if none)
        //   hasOverlap    = they already have a confirmed game at the same time
        // Returns "" if they can join.
        public static string ValidJoin(clsGame game, bool playerActive, string currentStatus, bool hasOverlap)
        {
            if (!playerActive)
            {
                return "Your account is not active.";
            }
            if (game == null || game.GameID == 0)
            {
                return "Game not found.";
            }
            if (game.Status != "Open")
            {
                return "This game is not open for joining.";
            }
            if (game.HasStarted)
            {
                return "This game has already started.";
            }
            if (currentStatus == "Confirmed")
            {
                return "You have already joined this game.";
            }
            if (game.PlacesLeft <= 0)
            {
                return "This game is full. Try another session.";
            }
            if (hasOverlap)
            {
                return "This overlaps a game you have already joined.";
            }
            return "";
        }

        // Can this player leave this game?
        public static string ValidLeave(clsGame game, int playerId, string currentStatus)
        {
            if (game == null || game.GameID == 0)
            {
                return "Game not found.";
            }
            if (game.OrganiserID == playerId)
            {
                return "Organisers cannot leave their own game - cancel the game instead.";
            }
            if (game.Status != "Open" || game.HasStarted)
            {
                return "You can only leave before the game starts.";
            }
            if (currentStatus != "Confirmed")
            {
                return "You do not have a confirmed place in this game.";
            }
            return "";
        }

        // Attendance must be one of Confirmed / Attended / NoShow
        public static string ValidAttendance(string status)
        {
            if (!AttendanceStatuses.Contains(status ?? ""))
            {
                return "Choose Attended, No-show or Confirmed.";
            }
            return "";
        }

        // Only the organiser may record attendance, and only after the game has ended.
        // targetStatus = the target player's current registration status ("" if none).
        public static string ValidRecordAttendance(clsGame game, int actorId, string targetStatus, string newStatus)
        {
            if (game == null || game.GameID == 0)
            {
                return "Game not found.";
            }
            if (game.OrganiserID != actorId)
            {
                return "Only the organiser can record attendance.";
            }
            if (!game.HasEnded || (game.Status != "Open" && game.Status != "Completed"))
            {
                return "Attendance can only be recorded after the game has ended.";
            }
            if (targetStatus == "" || targetStatus == "Cancelled")
            {
                return "This player does not have an active place in the game.";
            }
            return ValidAttendance(newStatus);
        }
    }
}
