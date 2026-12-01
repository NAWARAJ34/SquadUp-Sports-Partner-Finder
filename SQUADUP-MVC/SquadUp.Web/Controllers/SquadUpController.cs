// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// PRESENTATION LAYER - SquadUpController (base class for all controllers)
// Gives every controller the signed-in player's ID and two helpers for
// showing a green "message" or red "error" banner on the next page.
// =====================================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace SquadUp.Web.Controllers
{
    public abstract class SquadUpController : Controller
    {
        // The PlayerID stored in the sign-in cookie (0 if not signed in).
        // This is the ONLY place the app gets "who is doing this" from.
        protected int CurrentPlayerId
        {
            get
            {
                string value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out int id) ? id : 0;
            }
        }

        protected void ShowMessage(string message)
        {
            TempData["Message"] = message;
        }

        protected void ShowError(string error)
        {
            TempData["Error"] = error;
        }

        // Writes the sign-in cookie for this player (used by the Admin component's login)
        protected async Task SignInPlayer(int playerId, string displayName)
        {
            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, playerId.ToString()),
                new Claim(ClaimTypes.Name, displayName)
            };
            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }

        protected async Task SignOutPlayer()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
