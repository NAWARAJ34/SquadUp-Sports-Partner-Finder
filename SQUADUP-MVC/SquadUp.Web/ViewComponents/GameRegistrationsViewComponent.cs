// OWNER: REGISTRATION component - Game Registrations
// =====================================================================
// PRESENTATION LAYER - GameRegistrationsViewComponent   (REGISTRATION component)
// The "Players" panel shown at the bottom of the Management component's game page:
// participant list, Join / Rejoin / Leave buttons and the attendance link.
//
// How it links to the Management component:  Views/Games/Details.cshtml contains
//     <partial name="_Registrations" model="g" optional="true" />
// and this component's Views/Shared/_Registrations.cshtml runs this component.
// =====================================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.Models;
using SquadUp.Web.ViewModels;

namespace SquadUp.Web.ViewComponents
{
    public class GameRegistrationsViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke(clsGame game)
        {
            int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out int playerId);

            clsRegistrationCollection registrations = new clsRegistrationCollection();
            registrations.FilterByGame(game.GameID);
            clsRegistration mine = registrations.RegistrationList.FirstOrDefault(r => r.PlayerID == playerId);

            RegistrationPanelViewModel model = new RegistrationPanelViewModel
            {
                Game = game,
                Participants = registrations.RegistrationList.Where(r => r.Status != "Cancelled").ToList(),
                MyStatus = mine == null ? "" : mine.Status,
                IsOrganiser = game.OrganiserID == playerId
            };
            return View(model);
        }
    }
}
