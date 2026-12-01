// OWNER: MANAGEMENT component - Game Management
// =====================================================================
// PRESENTATION LAYER - GamesController   (MANAGEMENT component)
//   Index   - LIST + FILTER upcoming games
//   Details - FIND one game (the Registration component's players panel plugs into this page)
//   Hosted  - LIST the games I organise
//   Create / Edit - ADD and EDIT
//   Publish / Cancel / Complete / Delete - organiser actions
// =====================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.Models;
using SquadUp.Web.ViewModels;

namespace SquadUp.Web.Controllers
{
    [Authorize]
    public class GamesController : SquadUpController
    {
        // ---------- LIST + FILTER ----------
        public IActionResult Index(string sport, string skill, string date, string search)
        {
            DateTime? onDate = null;
            if (DateTime.TryParse(date, out DateTime parsed))
            {
                onDate = parsed.Date;
            }

            clsGameCollection games = new clsGameCollection();
            games.FilterUpcoming(sport, skill, onDate, search);

            // Remember the filter values so the form keeps them
            ViewBag.Sport = sport;
            ViewBag.Skill = skill;
            ViewBag.Date = date;
            ViewBag.Search = search;
            return View(games.GameList);
        }

        // ---------- FIND ----------
        public IActionResult Details(int id)
        {
            clsGame game = new clsGame();
            if (!game.Find(id))
            {
                return NotFound();
            }
            // Drafts are private to their organiser
            if (game.Status == "Draft" && game.OrganiserID != CurrentPlayerId)
            {
                return NotFound();
            }
            ViewBag.IsOrganiser = game.OrganiserID == CurrentPlayerId;
            return View(game);
        }

        // ---------- LIST my hosted games ----------
        public IActionResult Hosted()
        {
            clsGameCollection games = new clsGameCollection();
            games.FilterByOrganiser(CurrentPlayerId);
            return View(games.GameList);
        }

        // ---------- ADD ----------
        [HttpGet]
        public IActionResult Create()
        {
            // Sensible defaults: tomorrow 18:00 - 19:00, 10 places
            DateTime start = DateTime.Today.AddDays(1).AddHours(18);
            GameForm form = new GameForm
            {
                Sport = "Football",
                SkillLevel = "Mixed",
                Capacity = "10",
                StartAt = start.ToString(GameForm.InputDateFormat),
                EndAt = start.AddHours(1).ToString(GameForm.InputDateFormat)
            };
            return View(form);
        }

        [HttpPost]
        public IActionResult Create(GameForm form)
        {
            clsGame game = new clsGame();
            string error = game.Valid(form.Title, form.Sport, form.Venue, form.StartAt,
                                      form.EndAt, form.SkillLevel, form.Capacity);
            if (error != "")
            {
                ViewBag.Error = error;
                return View(form);
            }

            clsGameCollection games = new clsGameCollection();
            games.ThisGame = form.ToGame(CurrentPlayerId);
            int newId = games.Add();

            ShowMessage("Draft saved. Publish it when you are ready for players to join.");
            return RedirectToAction("Details", new { id = newId });
        }

        // ---------- EDIT ----------
        [HttpGet]
        public IActionResult Edit(int id)
        {
            clsGame game = new clsGame();
            if (!game.Find(id) || game.OrganiserID != CurrentPlayerId)
            {
                return NotFound();
            }
            return View(GameForm.FromGame(game));
        }

        [HttpPost]
        public IActionResult Edit(int id, GameForm form)
        {
            form.GameID = id;
            clsGame game = new clsGame();
            string error = game.Valid(form.Title, form.Sport, form.Venue, form.StartAt,
                                      form.EndAt, form.SkillLevel, form.Capacity);
            if (error == "")
            {
                clsGameCollection games = new clsGameCollection();
                games.ThisGame = form.ToGame(CurrentPlayerId);
                error = games.Update(CurrentPlayerId);
            }
            if (error != "")
            {
                ViewBag.Error = error;
                return View(form);
            }

            ShowMessage("Game updated.");
            return RedirectToAction("Details", new { id });
        }

        // ---------- ORGANISER ACTIONS ----------
        [HttpPost]
        public IActionResult Publish(int id)
        {
            string error = new clsGameCollection().Publish(id, CurrentPlayerId);
            Report(error, "Game published - your place is reserved and players can now join.");
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public IActionResult Cancel(int id)
        {
            string error = new clsGameCollection().Cancel(id, CurrentPlayerId);
            Report(error, "Game cancelled. Everyone's place has been released.");
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public IActionResult Complete(int id)
        {
            string error = new clsGameCollection().Complete(id, CurrentPlayerId);
            Report(error, "Game marked as Completed.");
            return RedirectToAction("Details", new { id });
        }

        // ---------- DELETE ----------
        [HttpPost]
        public IActionResult Delete(int id)
        {
            string error = new clsGameCollection().Delete(id, CurrentPlayerId);
            if (error != "")
            {
                ShowError(error);
                return RedirectToAction("Details", new { id });
            }
            ShowMessage("Draft deleted.");
            return RedirectToAction("Hosted");
        }

        private void Report(string error, string successMessage)
        {
            if (error == "")
            {
                ShowMessage(successMessage);
            }
            else
            {
                ShowError(error);
            }
        }
    }
}
