// OWNER: ADMIN component - Player Profiles
// =====================================================================
// PRESENTATION LAYER - PlayersController   (ADMIN component)
//   Index   - LIST + FILTER players (public fields only)
//   Details - FIND one player's public profile
//   Profile - EDIT your own profile
//   Deactivate / Delete - your own account only
// [Authorize] = you must be signed in to use any of these pages.
// =====================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.Models;
using SquadUp.Web.ViewModels;

namespace SquadUp.Web.Controllers
{
    [Authorize]
    public class PlayersController : SquadUpController
    {
        // ---------- LIST + FILTER ----------
        public IActionResult Index(string name, string sport)
        {
            clsPlayerCollection players = new clsPlayerCollection();
            if (string.IsNullOrWhiteSpace(name) && string.IsNullOrEmpty(sport))
            {
                players.ListAll();              // LIST - no filter typed
            }
            else
            {
                players.Filter(name, sport);    // FILTER - by name and/or sport
            }

            ViewBag.Name = name;
            ViewBag.Sport = sport;
            return View(players.PlayerList);
        }

        // ---------- FIND (public profile) ----------
        public IActionResult Details(int id)
        {
            clsPlayer player = new clsPlayer();
            if (!player.Find(id) || !player.IsActive)
            {
                return NotFound();
            }
            // Only public fields reach the page - never email or password hash
            return View(player.PublicProfile());
        }

        // ---------- EDIT my profile ----------
        [HttpGet]
        public IActionResult Profile()
        {
            clsPlayer player = new clsPlayer();
            player.Find(CurrentPlayerId);

            PlayerForm form = new PlayerForm
            {
                DisplayName = player.DisplayName,
                Email = player.Email,
                PreferredSport = player.PreferredSport,
                Bio = player.Bio
            };
            return View(form);
        }

        [HttpPost]
        public async Task<IActionResult> Profile(PlayerForm form)
        {
            clsPlayer player = new clsPlayer();
            clsPlayerCollection players = new clsPlayerCollection();

            string error = player.Valid(form.DisplayName, form.Email, form.PreferredSport, form.Bio);
            if (error == "" && players.EmailInUse(form.Email, CurrentPlayerId))
            {
                error += "Another account already uses this email. ";
            }
            if (error != "")
            {
                ViewBag.Error = error;
                return View(form);
            }

            // Always update the SIGNED-IN player - never an ID sent by the browser
            players.ThisPlayer = new clsPlayer
            {
                PlayerID = CurrentPlayerId,
                DisplayName = form.DisplayName.Trim(),
                Email = form.Email.Trim().ToLower(),
                PreferredSport = form.PreferredSport ?? "",
                Bio = (form.Bio ?? "").Trim()
            };
            error = players.Update(CurrentPlayerId);
            if (error != "")
            {
                ViewBag.Error = error;
                return View(form);
            }

            // Refresh the name shown in the menu
            await SignInPlayer(players.ThisPlayer.PlayerID, players.ThisPlayer.DisplayName);
            ShowMessage("Profile saved.");
            return RedirectToAction("Profile");
        }

        // ---------- DEACTIVATE ----------
        [HttpPost]
        public async Task<IActionResult> Deactivate()
        {
            clsPlayerCollection players = new clsPlayerCollection();
            string error = players.Deactivate(CurrentPlayerId);
            if (error != "")
            {
                ShowError(error);
                return RedirectToAction("Profile");
            }
            await SignOutPlayer();
            ShowMessage("Your account has been deactivated.");
            return RedirectToAction("Index", "Home");
        }

        // ---------- DELETE ----------
        [HttpPost]
        public async Task<IActionResult> Delete()
        {
            clsPlayerCollection players = new clsPlayerCollection();
            string error = players.Delete(CurrentPlayerId);
            if (error != "")
            {
                ShowError(error);
                return RedirectToAction("Profile");
            }
            await SignOutPlayer();
            ShowMessage("Your account has been deleted.");
            return RedirectToAction("Index", "Home");
        }
    }
}
