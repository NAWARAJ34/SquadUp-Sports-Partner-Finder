// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// PRESENTATION LAYER - HomeController   (TEAM FILE - shared skeleton)
// The landing page (signed out), and the GAMES menu page (signed in).
// It only LINKS to each component's pages, so it works no matter which
// member components have been added yet.
// =====================================================================

using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.ViewModels;

namespace SquadUp.Web.Controllers
{
    public class HomeController : SquadUpController
    {
        // Signed out: welcome page.  Signed in: straight to the player's own profile page.
        public IActionResult Index()
        {
            if (CurrentPlayerId == 0)
            {
                return View("Welcome");
            }
            return RedirectToAction("Profile", "Players");
        }

        // The GAMES page (main menu for games): find, host, hosting, my games, attendance.
        // It only LINKS to the Management and Registration pages.
        public IActionResult Games()
        {
            if (CurrentPlayerId == 0)
            {
                return RedirectToAction("Login", "Account");
            }
            HomeViewModel model = new HomeViewModel { PlayerName = User.Identity.Name };
            return View(model);
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
