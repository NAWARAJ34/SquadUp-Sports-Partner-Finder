// OWNER: ADMIN component - Player Profiles
// =====================================================================
// MIDDLE LAYER - clsPlayer   (ADMIN component: Player Profiles)
// One player. Properties match the columns of the Players table.
//   Find()  - loads one player from the database
//   Valid() - checks the data typed into a form (no database needed,
//             so it can be unit tested - see the separate SquadUp.Tests download)
// =====================================================================

using System.Data;
using System.Text.RegularExpressions;
using SquadUp.Web.Data;

namespace SquadUp.Web.Models
{
    public class clsPlayer
    {
        // Allowed values for PreferredSport (same list as the CHECK constraint in SQL)
        public static readonly string[] Sports = clsLists.Sports;

        // ---------- Properties (one per table column) ----------
        public int PlayerID { get; set; }
        public string DisplayName { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string PreferredSport { get; set; } = "";
        public string Bio { get; set; } = "";
        public bool IsActive { get; set; } = true;

        // ---------- FIND ----------
        // Loads the player with this ID. Returns true if found.
        public bool Find(int playerId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", playerId);
            db.Execute("sproc_Players_FilterByPlayerID");
            if (db.Count == 1)
            {
                Load(db.DataTable.Rows[0]);
                return true;
            }
            return false;
        }

        // Loads the player with this email. Returns true if found.
        public bool FindByEmail(string email)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@Email", (email ?? "").Trim().ToLower());
            db.Execute("sproc_Players_FilterByEmail");
            if (db.Count == 1)
            {
                Load(db.DataTable.Rows[0]);
                return true;
            }
            return false;
        }

        // Copies one database row into this object
        public void Load(DataRow row)
        {
            PlayerID = RowReader.Number(row, "PlayerID");
            DisplayName = RowReader.Text(row, "DisplayName");
            Email = RowReader.Text(row, "Email");
            PasswordHash = RowReader.Text(row, "PasswordHash");
            PreferredSport = RowReader.Text(row, "PreferredSport");
            Bio = RowReader.Text(row, "Bio");
            IsActive = RowReader.Flag(row, "IsActive");
        }

        // ---------- VALIDATION ----------
        // Returns "" if everything is valid, otherwise a list of error messages.
        public string Valid(string displayName, string email, string preferredSport, string bio)
        {
            string error = "";
            displayName = (displayName ?? "").Trim();
            email = (email ?? "").Trim();
            preferredSport = preferredSport ?? "";
            bio = bio ?? "";

            // Display name: required, 1 to 50 characters
            if (displayName.Length == 0)
            {
                error += "The display name may not be blank. ";
            }
            if (displayName.Length > 50)
            {
                error += "The display name must be 50 characters or fewer. ";
            }

            // Email: required, max 150 characters, must look like an email address
            if (email.Length == 0)
            {
                error += "The email may not be blank. ";
            }
            else if (email.Length > 150)
            {
                error += "The email must be 150 characters or fewer. ";
            }
            else if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                error += "Enter a valid email address (for example name@example.com). ";
            }

            // Preferred sport: optional, but must be one of the list
            if (preferredSport != "" && !Sports.Contains(preferredSport))
            {
                error += "Choose a sport from the list. ";
            }

            // Bio: optional, max 300 characters
            if (bio.Length > 300)
            {
                error += "The bio must be 300 characters or fewer. ";
            }

            return error;
        }

        // ---------- PRIVACY ----------
        // A copy that is safe to show other players: email and password hash removed
        // (System Specification: public profile = display name, preferred sport, bio).
        public clsPlayer PublicProfile()
        {
            return new clsPlayer
            {
                PlayerID = PlayerID,
                DisplayName = DisplayName,
                PreferredSport = PreferredSport,
                Bio = Bio,
                IsActive = IsActive,
                Email = "",
                PasswordHash = ""
            };
        }

        // ---------- ACCOUNT RULES (unit tested) ----------

        // Sign-in: the account must exist, the password must match the stored hash
        // and the account must be active. Same message for every failure on purpose.
        public static string ValidSignIn(clsPlayer player, string password)
        {
            if (player == null || player.PlayerID == 0
                || !clsSecurity.VerifyPassword(password, player.PasswordHash)
                || !player.IsActive)
            {
                return "Email or password is incorrect, or the account has been deactivated.";
            }
            return "";
        }

        // A player may only change their OWN profile (no cross-account edits)
        public static string ValidOwner(int actorId, int playerId)
        {
            if (actorId <= 0 || actorId != playerId)
            {
                return "You can only change your own profile.";
            }
            return "";
        }

        // Deactivate / delete: upcoming games must be left or cancelled first
        public static string ValidDeactivate(int upcomingCommitments)
        {
            if (upcomingCommitments > 0)
            {
                return "Leave your upcoming games and cancel the games you host before deactivating or deleting your account.";
            }
            return "";
        }

        // New password + confirmation (used by Register, Change password and Reset password)
        public static string ValidNewPassword(string newPassword, string confirmPassword)
        {
            string error = ValidPassword(newPassword);
            if ((newPassword ?? "") != (confirmPassword ?? ""))
            {
                error += "The two passwords do not match. ";
            }
            return error;
        }

        // Change password: the current password must be right and the new one must be different
        public static string ValidChangePassword(clsPlayer player, string currentPassword,
                                                 string newPassword, string confirmPassword)
        {
            if (player == null || player.PlayerID == 0
                || !clsSecurity.VerifyPassword(currentPassword, player.PasswordHash))
            {
                return "Your current password is not correct. ";
            }
            string error = ValidNewPassword(newPassword, confirmPassword);
            if (error == "" && newPassword == currentPassword)
            {
                error += "The new password must be different from the current one. ";
            }
            return error;
        }

        // Password rules: 8 to 64 characters with at least one letter and one number
        public static string ValidPassword(string password)
        {
            string error = "";
            password = password ?? "";

            if (password.Length < 8)
            {
                error += "The password must be at least 8 characters. ";
            }
            if (password.Length > 64)
            {
                error += "The password must be 64 characters or fewer. ";
            }
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            {
                error += "The password must contain at least one letter and one number. ";
            }
            return error;
        }
    }
}
