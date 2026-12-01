// OWNER: ADMIN component - Player Profiles
// =====================================================================
// PRESENTATION LAYER - AccountController   (ADMIN component)
// Register (ADD a player), Login, Logout,
// Change password, Forgot password and Reset password.
// =====================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.Models;
using SquadUp.Web.ViewModels;

namespace SquadUp.Web.Controllers
{
    public class AccountController : SquadUpController
    {
        private readonly IWebHostEnvironment environment;

        // ASP.NET gives us the environment so we know if we are in Development
        public AccountController(IWebHostEnvironment environment)
        {
            this.environment = environment;
        }

        // ---------- LOGIN ----------
        [HttpGet]
        public IActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password, string returnUrl)
        {
            clsPlayerCollection players = new clsPlayerCollection();
            clsPlayer player = players.SignIn(email, password);

            if (player == null)
            {
                // Same message for every failure so attackers cannot tell which emails exist
                ViewBag.Error = "Email or password is incorrect, or the account has been deactivated.";
                ViewBag.Email = email;
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            await SignInPlayer(player.PlayerID, player.DisplayName);
            ShowMessage("Welcome back, " + player.DisplayName + "!");

            // Only redirect to pages on THIS site
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        // ---------- REGISTER ----------
        [HttpGet]
        public IActionResult Register()
        {
            return View(new PlayerForm());
        }

        [HttpPost]
        public async Task<IActionResult> Register(PlayerForm form)
        {
            clsPlayer player = new clsPlayer();
            clsPlayerCollection players = new clsPlayerCollection();

            // 1. Validate everything typed in
            string error = player.Valid(form.DisplayName, form.Email, form.PreferredSport, form.Bio);
            error += clsPlayer.ValidNewPassword(form.Password, form.ConfirmPassword);
            if (error == "" && players.EmailInUse(form.Email, 0))
            {
                error += "An account with this email already exists. ";
            }

            if (error != "")
            {
                ViewBag.Error = error;
                form.Password = "";
                form.ConfirmPassword = "";
                return View(form);
            }

            // 2. Save the new player (password is hashed, never stored as typed)
            players.ThisPlayer = new clsPlayer
            {
                DisplayName = form.DisplayName.Trim(),
                Email = form.Email.Trim().ToLower(),
                PasswordHash = clsSecurity.HashPassword(form.Password),
                PreferredSport = form.PreferredSport ?? "",
                Bio = (form.Bio ?? "").Trim()
            };
            players.ThisPlayer.PlayerID = players.Add();

            // 3. Sign them straight in
            await SignInPlayer(players.ThisPlayer.PlayerID, players.ThisPlayer.DisplayName);
            ShowMessage("Account created. Welcome to SQUADUP!");
            return RedirectToAction("Index", "Home");
        }

        // ---------- CHANGE PASSWORD (signed in) ----------
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            string error = new clsPlayerCollection().ChangePassword(CurrentPlayerId, currentPassword, newPassword, confirmPassword);
            if (error != "")
            {
                ViewBag.Error = error;
                return View();
            }
            ShowMessage("Your password has been changed.");
            return RedirectToAction("Profile", "Players");
        }

        // ---------- FORGOT PASSWORD ----------
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ForgotPassword(string email)
        {
            string token = new clsPlayerCollection().RequestPasswordReset(email);

            if (token != "")
            {
                string link = Url.Action("ResetPassword", "Account", new { token }, Request.Scheme);

                // No email server is set up for this coursework project.
                // In a real deployment this link would be EMAILED to the player.
                // While developing, it is written to the terminal (never shown on the page).
                if (environment.IsDevelopment())
                {
                    Console.WriteLine("SQUADUP: password reset link for " + email + ": " + link);
                }
            }

            // Same message whether or not the email exists (protects players' privacy)
            ViewBag.Sent = true;
            return View();
        }

        // ---------- RESET PASSWORD (from the link) ----------
        [HttpGet]
        public IActionResult ResetPassword(string token)
        {
            if (!new clsPlayerCollection().ResetTokenIsValid(token))
            {
                ViewBag.Invalid = true;
            }
            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        public IActionResult ResetPassword(string token, string newPassword, string confirmPassword)
        {
            string error = new clsPlayerCollection().ResetPassword(token, newPassword, confirmPassword);
            if (error != "")
            {
                ViewBag.Error = error;
                ViewBag.Token = token;
                return View();
            }
            ShowMessage("Your password has been reset. You can now sign in.");
            return RedirectToAction("Login");
        }

        // ---------- LOGOUT ----------
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await SignOutPlayer();
            ShowMessage("You have signed out.");
            return RedirectToAction("Index", "Home");
        }
    }
}
