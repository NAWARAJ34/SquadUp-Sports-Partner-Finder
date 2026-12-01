// OWNER: ADMIN component - Player Profiles
// =====================================================================
// TESTS - ADMIN component: clsPlayer.Valid  (boundary tests used for the test logs)
// Pattern for each field: extreme min, min-1, min, min+1, max-1, max,
// max+1, mid, extreme max.  "" from Valid() means the data passed.
// =====================================================================

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SquadUp.Web.Models;

namespace SquadUp.Tests
{
    [TestClass]
    public class tstPlayer
    {
        // Good test data - each test changes ONE field only
        private const string DisplayName = "Alex Player";
        private const string Email = "player@example.com";
        private const string Sport = "Football";
        private const string Bio = "Plays five-a-side.";

        private static string Check(string displayName = DisplayName, string email = Email,
                                    string sport = Sport, string bio = Bio)
        {
            return new clsPlayer().Valid(displayName, email, sport, bio);
        }

        [TestMethod] public void InstanceOK() { Assert.IsNotNull(new clsPlayer()); }
        [TestMethod] public void ValidMethodOK() { Assert.AreEqual("", Check()); }

        // ---------- DisplayName (required, 1-50) ----------
        [TestMethod] public void DisplayNameMinLessOne() { Assert.AreNotEqual("", Check(displayName: "")); }
        [TestMethod] public void DisplayNameOnlySpaces() { Assert.AreNotEqual("", Check(displayName: "     ")); }
        [TestMethod] public void DisplayNameMin() { Assert.AreEqual("", Check(displayName: "a")); }
        [TestMethod] public void DisplayNameMinPlusOne() { Assert.AreEqual("", Check(displayName: "aa")); }
        [TestMethod] public void DisplayNameMaxLessOne() { Assert.AreEqual("", Check(displayName: new string('a', 49))); }
        [TestMethod] public void DisplayNameMax() { Assert.AreEqual("", Check(displayName: new string('a', 50))); }
        [TestMethod] public void DisplayNameMaxPlusOne() { Assert.AreNotEqual("", Check(displayName: new string('a', 51))); }
        [TestMethod] public void DisplayNameMid() { Assert.AreEqual("", Check(displayName: new string('a', 25))); }
        [TestMethod] public void DisplayNameExtremeMax() { Assert.AreNotEqual("", Check(displayName: new string('a', 500))); }

        // ---------- Email (required, valid format, max 150) ----------
        [TestMethod] public void EmailBlank() { Assert.AreNotEqual("", Check(email: "")); }
        [TestMethod] public void EmailMin() { Assert.AreEqual("", Check(email: "a@b.c")); }
        [TestMethod] public void EmailMaxLessOne() { Assert.AreEqual("", Check(email: new string('a', 142) + "@ab.com")); }  // 149
        [TestMethod] public void EmailMax() { Assert.AreEqual("", Check(email: new string('a', 143) + "@ab.com")); }       // 150
        [TestMethod] public void EmailMaxPlusOne() { Assert.AreNotEqual("", Check(email: new string('a', 144) + "@ab.com")); } // 151
        [TestMethod] public void EmailExtremeMax() { Assert.AreNotEqual("", Check(email: new string('a', 1000) + "@ab.com")); }
        [TestMethod] public void EmailNoAt() { Assert.AreNotEqual("", Check(email: "player.example.com")); }
        [TestMethod] public void EmailNoDot() { Assert.AreNotEqual("", Check(email: "player@example")); }
        [TestMethod] public void EmailWithSpace() { Assert.AreNotEqual("", Check(email: "player one@example.com")); }

        // ---------- PreferredSport (optional, from list) ----------
        [TestMethod] public void SportBlankAllowed() { Assert.AreEqual("", Check(sport: "")); }
        [TestMethod] public void SportEveryValidValue()
        {
            foreach (string sport in clsPlayer.Sports) { Assert.AreEqual("", Check(sport: sport)); }
        }
        [TestMethod] public void SportInvalid() { Assert.AreNotEqual("", Check(sport: "Rugby")); }

        // ---------- Bio (optional, max 300) ----------
        [TestMethod] public void BioBlank() { Assert.AreEqual("", Check(bio: "")); }
        [TestMethod] public void BioMaxLessOne() { Assert.AreEqual("", Check(bio: new string('b', 299))); }
        [TestMethod] public void BioMax() { Assert.AreEqual("", Check(bio: new string('b', 300))); }
        [TestMethod] public void BioMaxPlusOne() { Assert.AreNotEqual("", Check(bio: new string('b', 301))); }
        [TestMethod] public void BioMid() { Assert.AreEqual("", Check(bio: new string('b', 150))); }

        // ---------- Password (8-64, letter + number) ----------
        [TestMethod] public void PasswordMinLessOne() { Assert.AreNotEqual("", clsPlayer.ValidPassword("abcdef1")); }
        [TestMethod] public void PasswordMin() { Assert.AreEqual("", clsPlayer.ValidPassword("abcdefg1")); }
        [TestMethod] public void PasswordMax() { Assert.AreEqual("", clsPlayer.ValidPassword(new string('a', 63) + "1")); }
        [TestMethod] public void PasswordMaxPlusOne() { Assert.AreNotEqual("", clsPlayer.ValidPassword(new string('a', 64) + "1")); }
        [TestMethod] public void PasswordNoNumber() { Assert.AreNotEqual("", clsPlayer.ValidPassword("abcdefghij")); }
        [TestMethod] public void PasswordNoLetter() { Assert.AreNotEqual("", clsPlayer.ValidPassword("1234567890")); }

        // ---------- Password hashing ----------
        [TestMethod] public void HashIsNotPlainText() { Assert.AreNotEqual("Example#Pass42", clsSecurity.HashPassword("Example#Pass42")); }
        [TestMethod] public void HashVerifiesCorrectPassword()
        {
            string hash = clsSecurity.HashPassword("Example#Pass42");
            Assert.IsTrue(clsSecurity.VerifyPassword("Example#Pass42", hash));
        }
        [TestMethod] public void HashRejectsWrongPassword()
        {
            string hash = clsSecurity.HashPassword("Example#Pass42");
            Assert.IsFalse(clsSecurity.VerifyPassword("password123!", hash));
        }
        [TestMethod] public void SamePasswordGivesDifferentHashes()
        {
            Assert.AreNotEqual(clsSecurity.HashPassword("Example#Pass42"), clsSecurity.HashPassword("Example#Pass42"));
        }
        // ---------- Sign-in (spec: correct / incorrect sign-in) ----------
        private static clsPlayer Account(bool active = true)
        {
            return new clsPlayer { PlayerID = 7, DisplayName = "Alex", PasswordHash = clsSecurity.HashPassword("Secret123"), IsActive = active };
        }
        [TestMethod] public void SignInCorrectPassword() { Assert.AreEqual("", clsPlayer.ValidSignIn(Account(), "Secret123")); }
        [TestMethod] public void SignInWrongPassword() { Assert.AreNotEqual("", clsPlayer.ValidSignIn(Account(), "Secret124")); }
        [TestMethod] public void SignInBlankPassword() { Assert.AreNotEqual("", clsPlayer.ValidSignIn(Account(), "")); }
        [TestMethod] public void SignInUnknownEmail() { Assert.AreNotEqual("", clsPlayer.ValidSignIn(new clsPlayer(), "Secret123")); }
        [TestMethod] public void SignInNoPlayer() { Assert.AreNotEqual("", clsPlayer.ValidSignIn(null, "Secret123")); }
        [TestMethod] public void SignInDeactivatedBlocked() { Assert.AreNotEqual("", clsPlayer.ValidSignIn(Account(active: false), "Secret123")); }

        // ---------- Cross-account edits (spec) ----------
        [TestMethod] public void OwnProfileEditAllowed() { Assert.AreEqual("", clsPlayer.ValidOwner(7, 7)); }
        [TestMethod] public void OtherProfileEditRejected() { Assert.AreNotEqual("", clsPlayer.ValidOwner(7, 8)); }
        [TestMethod] public void SignedOutEditRejected() { Assert.AreNotEqual("", clsPlayer.ValidOwner(0, 0)); }

        // ---------- Deactivation with unresolved commitments (spec) ----------
        [TestMethod] public void DeactivateNoCommitments() { Assert.AreEqual("", clsPlayer.ValidDeactivate(0)); }
        [TestMethod] public void DeactivateOneCommitmentRejected() { Assert.AreNotEqual("", clsPlayer.ValidDeactivate(1)); }
        [TestMethod] public void DeactivateManyCommitmentsRejected() { Assert.AreNotEqual("", clsPlayer.ValidDeactivate(5)); }

        // ---------- New password + confirmation (Register / Change / Reset) ----------
        [TestMethod] public void NewPasswordMatchingOK() { Assert.AreEqual("", clsPlayer.ValidNewPassword("Secret123", "Secret123")); }
        [TestMethod] public void NewPasswordMismatchRejected() { Assert.AreNotEqual("", clsPlayer.ValidNewPassword("Secret123", "Secret124")); }
        [TestMethod] public void NewPasswordTooShortRejected() { Assert.AreNotEqual("", clsPlayer.ValidNewPassword("abc12", "abc12")); }
        [TestMethod] public void NewPasswordBlankRejected() { Assert.AreNotEqual("", clsPlayer.ValidNewPassword("", "")); }

        // ---------- Change password ----------
        [TestMethod] public void ChangePasswordOK() { Assert.AreEqual("", clsPlayer.ValidChangePassword(Account(), "Secret123", "NewSecret456", "NewSecret456")); }
        [TestMethod] public void ChangePasswordWrongCurrentRejected() { Assert.AreNotEqual("", clsPlayer.ValidChangePassword(Account(), "Wrong999", "NewSecret456", "NewSecret456")); }
        [TestMethod] public void ChangePasswordSameAsOldRejected() { Assert.AreNotEqual("", clsPlayer.ValidChangePassword(Account(), "Secret123", "Secret123", "Secret123")); }
        [TestMethod] public void ChangePasswordMismatchRejected() { Assert.AreNotEqual("", clsPlayer.ValidChangePassword(Account(), "Secret123", "NewSecret456", "NewSecret457")); }
        [TestMethod] public void ChangePasswordWeakNewRejected() { Assert.AreNotEqual("", clsPlayer.ValidChangePassword(Account(), "Secret123", "short", "short")); }
        [TestMethod] public void ChangePasswordNoPlayerRejected() { Assert.AreNotEqual("", clsPlayer.ValidChangePassword(null, "Secret123", "NewSecret456", "NewSecret456")); }

        // ---------- Forgot password tokens ----------
        [TestMethod] public void ResetTokenIs64HexCharacters()
        {
            string token = clsPasswordReset.CreateToken();
            Assert.AreEqual(64, token.Length);
            Assert.IsTrue(clsPasswordReset.LooksValid(token));
        }
        [TestMethod] public void ResetTokensAreUnique() { Assert.AreNotEqual(clsPasswordReset.CreateToken(), clsPasswordReset.CreateToken()); }
        [TestMethod] public void ResetTokenHashIsNotTheToken()
        {
            string token = clsPasswordReset.CreateToken();
            Assert.AreNotEqual(token, clsPasswordReset.HashToken(token));
        }
        [TestMethod] public void ResetTokenHashIsRepeatable()
        {
            string token = clsPasswordReset.CreateToken();
            Assert.AreEqual(clsPasswordReset.HashToken(token), clsPasswordReset.HashToken(token));
        }
        [TestMethod] public void ResetTokenHashIs64Characters() { Assert.AreEqual(64, clsPasswordReset.HashToken("abc").Length); }
        [TestMethod] public void ResetTokenBlankRejected() { Assert.IsFalse(clsPasswordReset.LooksValid("")); }
        [TestMethod] public void ResetTokenNullRejected() { Assert.IsFalse(clsPasswordReset.LooksValid(null)); }
        [TestMethod] public void ResetTokenTooShortRejected() { Assert.IsFalse(clsPasswordReset.LooksValid(new string('A', 63))); }
        [TestMethod] public void ResetTokenTooLongRejected() { Assert.IsFalse(clsPasswordReset.LooksValid(new string('A', 65))); }
        [TestMethod] public void ResetTokenNonHexRejected() { Assert.IsFalse(clsPasswordReset.LooksValid(new string('Z', 64))); }

        // ---------- Public-field privacy (spec) ----------
        [TestMethod] public void PublicProfileHidesEmailAndHash()
        {
            clsPlayer player = new clsPlayer { PlayerID = 3, DisplayName = "Alex", Email = "alex@example.com", PasswordHash = "x.y.z", PreferredSport = "Football", Bio = "Hi" };
            clsPlayer shown = player.PublicProfile();
            Assert.AreEqual("", shown.Email);
            Assert.AreEqual("", shown.PasswordHash);
            Assert.AreEqual("Alex", shown.DisplayName);
            Assert.AreEqual("Football", shown.PreferredSport);
        }
    }
}
