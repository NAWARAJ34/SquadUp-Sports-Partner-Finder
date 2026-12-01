// OWNER: MANAGEMENT component - Game Management
// =====================================================================
// MIDDLE LAYER - clsGame   (MANAGEMENT component: Game Management)
// One game. Properties match the Games table, plus two read-only
// extras (OrganiserName and Occupancy).
//
// TIMES: as the specification says, StartAt / EndAt are stored in UTC.
// StartLocal / EndLocal give campus local time for the pages.
//
//   Find()          - loads one game from the database
//   Valid()         - checks the form data (no database = unit tested)
//   ValidEdit() ... - the organiser rules for each action (unit tested)
// =====================================================================

using System.Data;
using SquadUp.Web.Data;

namespace SquadUp.Web.Models
{
    public class clsGame
    {
        // Allowed values (agreed team lists - same as the SQL CHECK constraints)
        public static readonly string[] Sports = clsLists.Sports;
        public static readonly string[] SkillLevels = clsLists.SkillLevels;
        public const int MinCapacity = 2;
        public const int MaxCapacity = 30;
        public const int MaxHours = 2;              // longest a game may last

        // ---------- Properties (table columns) ----------
        public int GameID { get; set; }
        public int OrganiserID { get; set; }
        public string Title { get; set; } = "";
        public string Sport { get; set; } = "";
        public string Venue { get; set; } = "";
        public DateTime StartAt { get; set; }        // UTC
        public DateTime EndAt { get; set; }          // UTC
        public string SkillLevel { get; set; } = "";
        public int Capacity { get; set; }
        public string Status { get; set; } = "Draft";

        // ---------- Extra read-only information ----------
        public string OrganiserName { get; set; } = "";
        public int Occupancy { get; set; }          // places taken (includes the organiser)

        public int PlacesLeft
        {
            get { return Math.Max(0, Capacity - Occupancy); }
        }

        // Campus local time for display
        public DateTime StartLocal
        {
            get { return DateTime.SpecifyKind(StartAt, DateTimeKind.Utc).ToLocalTime(); }
        }

        public DateTime EndLocal
        {
            get { return DateTime.SpecifyKind(EndAt, DateTimeKind.Utc).ToLocalTime(); }
        }

        public bool HasStarted
        {
            get { return StartAt <= DateTime.UtcNow; }
        }

        public bool HasEnded
        {
            get { return EndAt <= DateTime.UtcNow; }
        }

        // ---------- FIND ----------
        public bool Find(int gameId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@GameID", gameId);
            db.Execute("sproc_Games_FilterByGameID");
            if (db.Count == 1)
            {
                Load(db.DataTable.Rows[0]);
                return true;
            }
            return false;
        }

        public void Load(DataRow row)
        {
            GameID = RowReader.Number(row, "GameID");
            OrganiserID = RowReader.Number(row, "OrganiserID");
            OrganiserName = RowReader.Text(row, "OrganiserName");
            Title = RowReader.Text(row, "Title");
            Sport = RowReader.Text(row, "Sport");
            Venue = RowReader.Text(row, "Venue");
            StartAt = RowReader.Date(row, "StartAt");
            EndAt = RowReader.Date(row, "EndAt");
            SkillLevel = RowReader.Text(row, "SkillLevel");
            Capacity = RowReader.Number(row, "Capacity");
            Status = RowReader.Text(row, "Status");
            Occupancy = RowReader.Number(row, "Occupancy");
        }

        // ---------- VALIDATION ----------
        // All values arrive as text, exactly as typed in the form (dates in campus
        // local time), so this can also test "invalid data type". Returns "" when valid.
        public string Valid(string title, string sport, string venue, string startAt,
                            string endAt, string skillLevel, string capacity)
        {
            string error = "";
            title = (title ?? "").Trim();
            venue = (venue ?? "").Trim();

            // Title: required, 1 to 80 characters
            if (title.Length == 0)
            {
                error += "The title may not be blank. ";
            }
            if (title.Length > 80)
            {
                error += "The title must be 80 characters or fewer. ";
            }

            // Venue: required, 1 to 120 characters
            if (venue.Length == 0)
            {
                error += "The venue may not be blank. ";
            }
            if (venue.Length > 120)
            {
                error += "The venue must be 120 characters or fewer. ";
            }

            // Sport and skill level must come from the lists
            if (!Sports.Contains(sport ?? ""))
            {
                error += "Choose a sport from the list. ";
            }
            if (!SkillLevels.Contains(skillLevel ?? ""))
            {
                error += "Choose a skill level from the list. ";
            }

            // Start: a real date, in the future, at most one year ahead
            bool startIsDate = DateTime.TryParse(startAt, out DateTime start);
            if (!startIsDate)
            {
                error += "The start is not a valid date and time. ";
            }
            else if (start <= DateTime.Now)
            {
                error += "The start must be in the future. ";
            }
            else if (start > DateTime.Now.AddYears(1))
            {
                error += "Games can be scheduled at most one year ahead. ";
            }

            // End: a real date, after the start, game at most 2 hours long (MaxHours)
            bool endIsDate = DateTime.TryParse(endAt, out DateTime end);
            if (!endIsDate)
            {
                error += "The end is not a valid date and time. ";
            }
            else if (startIsDate && end <= start)
            {
                error += "The end must be after the start. ";
            }
            else if (startIsDate && end > start.AddHours(MaxHours))
            {
                error += "A game can last at most " + MaxHours + " hours. ";
            }

            // Capacity: whole number from 2 to 30 (includes the organiser)
            if (!int.TryParse(capacity, out int places))
            {
                error += "Capacity must be a whole number. ";
            }
            else if (places < MinCapacity)
            {
                error += "Capacity must be at least 2 (you plus one other player). ";
            }
            else if (places > MaxCapacity)
            {
                error += "Capacity must be 30 or fewer. ";
            }

            return error;
        }

        // ---------- ORGANISER RULES (one per action) ----------
        // Each returns "" if the signed-in player (actorId) may do it.
        // Status changes allowed by the specification:
        //   Draft -> Open (publish) or Cancelled, future Open -> Cancelled, ended Open -> Completed

        // Only the organiser may change a game
        public string ValidOrganiser(int actorId)
        {
            if (GameID == 0)
            {
                return "Game not found.";
            }
            if (OrganiserID != actorId)
            {
                return "Only the organiser can change this game.";
            }
            return "";
        }

        // Edit: organiser, future Draft or Open game, capacity not below occupancy
        public string ValidEdit(int actorId, int newCapacity)
        {
            string error = ValidOrganiser(actorId);
            if (error != "")
            {
                return error;
            }
            if ((Status != "Draft" && Status != "Open") || HasStarted)
            {
                return "Only future Draft or Open games can be edited.";
            }
            if (newCapacity < Occupancy)
            {
                return "Capacity cannot be lower than the " + Occupancy + " players already in this game.";
            }
            return "";
        }

        // Publish: organiser, future Draft
        public string ValidPublish(int actorId)
        {
            string error = ValidOrganiser(actorId);
            if (error != "")
            {
                return error;
            }
            if (Status != "Draft" || HasStarted)
            {
                return "Only a future Draft game can be published.";
            }
            return "";
        }

        // Cancel: organiser, future Draft or Open
        public string ValidCancel(int actorId)
        {
            string error = ValidOrganiser(actorId);
            if (error != "")
            {
                return error;
            }
            if ((Status != "Draft" && Status != "Open") || HasStarted)
            {
                return "Only future Draft or Open games can be cancelled.";
            }
            return "";
        }

        // Complete: organiser, Open game that has ended
        public string ValidComplete(int actorId)
        {
            string error = ValidOrganiser(actorId);
            if (error != "")
            {
                return error;
            }
            if (Status != "Open" || !HasEnded)
            {
                return "Only an Open game that has finished can be marked Completed.";
            }
            return "";
        }

        // Delete: organiser, Draft that nobody has registered for
        public string ValidDelete(int actorId)
        {
            string error = ValidOrganiser(actorId);
            if (error != "")
            {
                return error;
            }
            if (Status != "Draft" || Occupancy > 0)
            {
                return "Only unused Draft games can be deleted. Cancel the game instead to keep its history.";
            }
            return "";
        }
    }
}
