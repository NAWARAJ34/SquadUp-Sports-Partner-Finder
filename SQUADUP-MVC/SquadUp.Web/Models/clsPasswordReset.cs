// OWNER: ADMIN component - Player Profiles
// =====================================================================
// MIDDLE LAYER - clsPasswordReset   (ADMIN component: Player Profiles)
// One-time "forgot password" tokens.
//   - The token is 32 random bytes written as 64 hex characters.
//   - Only its SHA-256 hash is saved in the PasswordResets table.
//   - A token works once and expires after 30 minutes.
// =====================================================================

using System.Security.Cryptography;
using System.Text;

namespace SquadUp.Web.Models
{
    public static class clsPasswordReset
    {
        public const int MinutesValid = 30;

        // A new random, URL-safe token (64 hex characters)
        public static string CreateToken()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        }

        // The SHA-256 hash of a token (what is stored in the database)
        public static string HashToken(string token)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(token ?? ""));
            return Convert.ToHexString(hash);
        }

        // A token from a link must be exactly 64 hex characters
        public static bool LooksValid(string token)
        {
            if (token == null || token.Length != 64)
            {
                return false;
            }
            return token.All(Uri.IsHexDigit);
        }
    }
}
