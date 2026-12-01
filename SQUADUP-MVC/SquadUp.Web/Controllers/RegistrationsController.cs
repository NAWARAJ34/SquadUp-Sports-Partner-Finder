// OWNER: REGISTRATION component - Game Registrations
// =====================================================================
// PRESENTATION LAYER - RegistrationsController   (REGISTRATION component)
//   MyGames    - LIST my upcoming games and history
//   Join       - ADD / REJOIN  (button on the game page)
//   Leave      - CANCEL my place
//   AttendanceGames - LIST my finished hosted games that need attendance
//   Attendance - organiser records Attended / NoShow after the game
// The players panel on the Management component's game page is ViewComponents/GameRegistrationsViewComponent.cs
// =====================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.Models;
using SquadUp.Web.ViewModels;

namespace SquadUp.Web.Controllers
{
    [Authorize]
    public class RegistrationsController : SquadUpController
    {
        // ---------- LIST ----------
        public IActionResult MyGames()
        {
            clsRegistrationCollection registrations = new clsRegistrationCollection();
            registrations.FilterByPlayer(CurrentPlayerId);
            return View(registrations.RegistrationList);
        }

        // ---------- JOIN / REJOIN ----------
        [HttpPost]
        public IActionResult Join(int gameId)
        {
            // The PlayerID always comes from the sign-in cookie, never from the form
            string error = new clsRegistrationCollection().Add(gameId, CurrentPlayerId);
            if (error == "")
            {
                ShowMessage("You're in! See you there.");
            }
            else
            {
                ShowError(error);
            }
            return RedirectToAction("Details", "Games", new { id = gameId });
        }

        // ---------- LEAVE ----------
        [HttpPost]
        public IActionResult Leave(int gameId)
        {
            string error = new clsRegistrationCollection().Cancel(gameId, CurrentPlayerId);
            if (error == "")
            {
                ShowMessage("You have left the game. You can rejoin while places are free.");
            }
            else
            {
                ShowError(error);
            }
            return RedirectToAction("Details", "Games", new { id = gameId });
        }

        // ---------- ATTENDANCE: list of my finished games ----------
        [HttpGet]
        public IActionResult AttendanceGames()
        {
            // My hosted games (Management component's class) that have ended
            clsGameCollection games = new clsGameCollection();
            games.FilterByOrganiser(CurrentPlayerId);
            List<clsGame> finished = games.GameList
                .Where(g => g.HasEnded && (g.Status == "Open" || g.Status == "Completed"))
                .OrderByDescending(g => g.StartAt)
                .ToList();
            return View(finished);
        }

        // ---------- ATTENDANCE: one game ----------
        [HttpGet]
        public IActionResult Attendance(int id)
        {
            clsGame game = new clsGame();
            if (!game.Find(id) || game.OrganiserID != CurrentPlayerId)
            {
                return NotFound();
            }
            clsRegistrationCollection registrations = new clsRegistrationCollection();
            registrations.FilterByGame(id);

            RegistrationPanelViewModel model = new RegistrationPanelViewModel
            {
                Game = game,
                Participants = registrations.RegistrationList.Where(r => r.Status != "Cancelled").ToList(),
                IsOrganiser = true
            };
            return View(model);
        }

        [HttpPost]
        public IActionResult Attendance(int id, int playerId, string status)
        {
            string error = new clsRegistrationCollection().RecordAttendance(id, playerId, status, CurrentPlayerId);
            if (error == "")
            {
                ShowMessage("Attendance saved.");
            }
            else
            {
                ShowError(error);
            }
            return RedirectToAction("Attendance", new { id });
        }
    }
}
