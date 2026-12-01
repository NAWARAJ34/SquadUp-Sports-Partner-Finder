// OWNER: ADMIN component - Player Profiles
// =====================================================================
// MIDDLE LAYER - clsPlayerCollection   (ADMIN component: Player Profiles)
// A list of players plus the actions that change the Players table:
//   ListAll / Filter  - LIST and FILTER
//   Add / Update      - ADD and EDIT
//   Deactivate/Delete - DELETE (with business rules)
//   SignIn            - LOGIN
//   ChangePassword / RequestPasswordReset / ResetPassword - password management
// =====================================================================

using SquadUp.Web.Data;

namespace SquadUp.Web.Models
{
    public class clsPlayerCollection
    {
        // The players found by the last List/Filter call
        public List<clsPlayer> PlayerList { get; private set; } = new List<clsPlayer>();

        // The single player used by Add / Update / Delete
        public clsPlayer ThisPlayer { get; set; } = new clsPlayer();

        public int Count
        {
            get { return PlayerList.Count; }
        }

        // ---------- LIST ----------
        public void ListAll()
        {
            clsDataConnection db = new clsDataConnection();
            db.Execute("sproc_Players_SelectAll");
            PopulateList(db);
        }

        // ---------- FILTER ----------
        // Blank values mean "any"
        public void Filter(string displayName, string sport)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@DisplayName", (displayName ?? "").Trim());
            db.AddParameter("@Sport", sport ?? "");
            db.Execute("sproc_Players_FilterByNameAndSport");
            PopulateList(db);
        }

        // ---------- ADD ----------
        // Saves ThisPlayer and returns the new PlayerID.
        // ThisPlayer.PasswordHash must already be hashed (clsSecurity.HashPassword).
        public int Add()
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@DisplayName", ThisPlayer.DisplayName.Trim());
            db.AddParameter("@Email", ThisPlayer.Email.Trim().ToLower());
            db.AddParameter("@PasswordHash", ThisPlayer.PasswordHash);
            db.AddParameter("@PreferredSport", ThisPlayer.PreferredSport ?? "");
            db.AddParameter("@Bio", ThisPlayer.Bio ?? "");
            return db.ExecuteScalar("sproc_Players_Insert");
        }

        // ---------- EDIT / UPDATE ----------
        // actorId = the signed-in player. Returns "" on success.
        public string Update(int actorId)
        {
            string error = clsPlayer.ValidOwner(actorId, ThisPlayer.PlayerID);
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", ThisPlayer.PlayerID);
            db.AddParameter("@DisplayName", ThisPlayer.DisplayName.Trim());
            db.AddParameter("@Email", ThisPlayer.Email.Trim().ToLower());
            db.AddParameter("@PreferredSport", ThisPlayer.PreferredSport ?? "");
            db.AddParameter("@Bio", ThisPlayer.Bio ?? "");
            db.Execute("sproc_Players_Update");
            return "";
        }

        // True if another player already uses this email
        public bool EmailInUse(string email, int ignorePlayerId)
        {
            clsPlayer existing = new clsPlayer();
            return existing.FindByEmail(email) && existing.PlayerID != ignorePlayerId;
        }

        // ---------- DEACTIVATE ----------
        // Returns "" on success, otherwise the reason it was refused.
        public string Deactivate(int playerId)
        {
            string error = clsPlayer.ValidDeactivate(CountUpcomingCommitments(playerId));
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", playerId);
            db.Execute("sproc_Players_Deactivate");
            return "";
        }

        // ---------- DELETE ----------
        // Only allowed when the player has no game history at all.
        public string Delete(int playerId)
        {
            string error = clsPlayer.ValidDeactivate(CountUpcomingCommitments(playerId));
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", playerId);
            int deleted = db.ExecuteScalar("sproc_Players_Delete");
            if (deleted == 0)
            {
                return "Your account has game history, so it cannot be deleted. Use Deactivate instead - this keeps the history for other players.";
            }
            return "";
        }

        // ---------- LOGIN ----------
        // Returns the player if the email + password are correct and the account is active, otherwise null.
        public clsPlayer SignIn(string email, string password)
        {
            clsPlayer player = new clsPlayer();
            player.FindByEmail(email);
            if (clsPlayer.ValidSignIn(player, password) != "")
            {
                return null;
            }
            return player;
        }

        // ---------- CHANGE PASSWORD (signed in) ----------
        public string ChangePassword(int actorId, string currentPassword, string newPassword, string confirmPassword)
        {
            clsPlayer player = new clsPlayer();
            player.Find(actorId);

            string error = clsPlayer.ValidChangePassword(player, currentPassword, newPassword, confirmPassword);
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", actorId);
            db.AddParameter("@PasswordHash", clsSecurity.HashPassword(newPassword));
            db.Execute("sproc_Players_UpdatePassword");
            return "";
        }

        // ---------- FORGOT PASSWORD ----------
        // Creates a one-time reset token for an ACTIVE account with this email.
        // Returns the token (to put in the reset link), or "" if there is no such account.
        // The page shows the same message either way, so nobody can find out which emails exist.
        public string RequestPasswordReset(string email)
        {
            clsPlayer player = new clsPlayer();
            if (!player.FindByEmail(email) || !player.IsActive)
            {
                return "";
            }
            string token = clsPasswordReset.CreateToken();

            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", player.PlayerID);
            db.AddParameter("@TokenHash", clsPasswordReset.HashToken(token));
            db.AddParameter("@ExpiresAt", DateTime.UtcNow.AddMinutes(clsPasswordReset.MinutesValid));
            db.Execute("sproc_PasswordResets_Insert");
            return token;
        }

        // True if a reset link is still usable (unused, not expired, active account)
        public bool ResetTokenIsValid(string token)
        {
            if (!clsPasswordReset.LooksValid(token))
            {
                return false;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@TokenHash", clsPasswordReset.HashToken(token));
            return db.ExecuteScalar("sproc_PasswordResets_FindValid") > 0;
        }

        // ---------- RESET PASSWORD (from the link) ----------
        public string ResetPassword(string token, string newPassword, string confirmPassword)
        {
            if (!clsPasswordReset.LooksValid(token))
            {
                return "This reset link is not valid. ";
            }
            string error = clsPlayer.ValidNewPassword(newPassword, confirmPassword);
            if (error != "")
            {
                return error;
            }
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@TokenHash", clsPasswordReset.HashToken(token));
            db.AddParameter("@PasswordHash", clsSecurity.HashPassword(newPassword));
            if (db.ExecuteScalar("sproc_PasswordResets_Use") != 1)
            {
                return "This reset link has expired or has already been used. Please request a new one. ";
            }
            return "";
        }

        private int CountUpcomingCommitments(int playerId)
        {
            clsDataConnection db = new clsDataConnection();
            db.AddParameter("@PlayerID", playerId);
            return db.ExecuteScalar("sproc_Players_CountUpcomingCommitments");
        }

        // Turns the rows returned by SQL into a list of clsPlayer objects
        private void PopulateList(clsDataConnection db)
        {
            PlayerList = new List<clsPlayer>();
            foreach (System.Data.DataRow row in db.DataTable.Rows)
            {
                clsPlayer player = new clsPlayer();
                player.Load(row);
                PlayerList.Add(player);
            }
        }
    }
}
