// OWNER: ADMIN component - Player Profiles
// =====================================================================
// PRESENTATION LAYER - PlayerForm
// Holds exactly what the user typed into the Register / Profile forms.
// Everything is text so clsPlayer.Valid() can check it.
// =====================================================================

namespace SquadUp.Web.ViewModels
{
    public class PlayerForm
    {
        public string DisplayName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        public string PreferredSport { get; set; }
        public string Bio { get; set; }
    }
}
