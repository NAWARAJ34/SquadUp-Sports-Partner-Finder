// OWNER: MANAGEMENT component - Game Management
// =====================================================================
// PRESENTATION LAYER - GameForm
// Holds exactly what the organiser typed into the Host / Edit game form.
// Everything is text so clsGame.Valid() can check it (including
// "not a number" and "not a date" cases).
// =====================================================================

using SquadUp.Web.Models;

namespace SquadUp.Web.ViewModels
{
    public class GameForm
    {
        // Format used by <input type="datetime-local">
        public const string InputDateFormat = "yyyy-MM-ddTHH:mm";

        public int GameID { get; set; }
        public string Title { get; set; }
        public string Sport { get; set; }
        public string Venue { get; set; }
        public string StartAt { get; set; }
        public string EndAt { get; set; }
        public string SkillLevel { get; set; }
        public string Capacity { get; set; }

        // Fill the form from an existing game (used by Edit)
        public static GameForm FromGame(clsGame game)
        {
            return new GameForm
            {
                GameID = game.GameID,
                Title = game.Title,
                Sport = game.Sport,
                Venue = game.Venue,
                StartAt = game.StartLocal.ToString(InputDateFormat),   // shown in campus local time
                EndAt = game.EndLocal.ToString(InputDateFormat),
                SkillLevel = game.SkillLevel,
                Capacity = game.Capacity.ToString()
            };
        }

        // Turn the (already validated) form into a clsGame.
        // The form uses campus local time; the database stores UTC (System Specification).
        public clsGame ToGame(int organiserId)
        {
            return new clsGame
            {
                GameID = GameID,
                OrganiserID = organiserId,
                Title = Title.Trim(),
                Sport = Sport,
                Venue = Venue.Trim(),
                StartAt = ToUtc(StartAt),
                EndAt = ToUtc(EndAt),
                SkillLevel = SkillLevel,
                Capacity = int.Parse(Capacity)
            };
        }

        private static DateTime ToUtc(string localText)
        {
            DateTime local = DateTime.SpecifyKind(DateTime.Parse(localText), DateTimeKind.Local);
            return local.ToUniversalTime();
        }
    }
}
