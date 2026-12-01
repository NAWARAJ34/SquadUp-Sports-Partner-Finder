// OWNER: REGISTRATION component - Game Registrations
// =====================================================================
// PRESENTATION LAYER - RegistrationPanelViewModel   (REGISTRATION component)
// What the players panel (on the game page) and the attendance page need.
// =====================================================================

using SquadUp.Web.Models;

namespace SquadUp.Web.ViewModels
{
    public class RegistrationPanelViewModel
    {
        public clsGame Game { get; set; }
        public List<clsRegistration> Participants { get; set; } = new List<clsRegistration>();
        public string MyStatus { get; set; } = "";     // signed-in player's status ("" = never joined)
        public bool IsOrganiser { get; set; }

        public bool CanJoin
        {
            get { return !IsOrganiser && Game.Status == "Open" && !Game.HasStarted && MyStatus != "Confirmed" && Game.PlacesLeft > 0; }
        }

        public bool CanLeave
        {
            get { return !IsOrganiser && Game.Status == "Open" && !Game.HasStarted && MyStatus == "Confirmed"; }
        }

        public bool CanRecordAttendance
        {
            get { return IsOrganiser && Game.HasEnded && (Game.Status == "Open" || Game.Status == "Completed"); }
        }
    }
}
