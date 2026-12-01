// OWNER: ADMIN component - Player Profiles
// =====================================================================
// MIDDLE LAYER - clsSecurity
// Password hashing. Plain-text passwords are NEVER stored.
// Uses PBKDF2 (SHA-256, 100,000 rounds, random 16-byte salt) built into .NET.
// Stored format:  iterations.salt.hash   (salt and hash in Base64)
// =====================================================================

using System.Security.Cryptography;
using System.Text;

namespace SquadUp.Web.Models
{
    public static class clsSecurity
    {
        private const int Iterations = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        // Turns a password into a salted hash that is safe to store
        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password ?? ""),
                                                    salt, Iterations, HashAlgorithmName.SHA256, HashSize);
            return Iterations + "." + Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
        }

        // Checks a typed password against a stored hash
        public static bool VerifyPassword(string password, string storedHash)
        {
            string[] parts = (storedHash ?? "").Split('.');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations))
            {
                return false;
            }

            try
            {
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expected = Convert.FromBase64String(parts[2]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password ?? ""),
                                                          salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                // Compare in constant time so timing cannot leak information
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
