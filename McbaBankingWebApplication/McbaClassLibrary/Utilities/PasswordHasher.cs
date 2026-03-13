using McbaBankingWebApplication.Utilities;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

//PasswordHasher
namespace McbaBankingWebApplication.Utilities
{
    //Hash the passwords
    public static class PasswordHasher
    {
        public static bool Verify(string password, string storedHash)
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 4) return false;

            var iterations = int.Parse(parts[1]);
            var salt = Convert.FromBase64String(parts[2]);
            var hash = Convert.FromBase64String(parts[3]);

            var pbkdf2 = KeyDerivation.Pbkdf2(
                password, salt, KeyDerivationPrf.HMACSHA1, iterations, hash.Length);

            return hash.SequenceEqual(pbkdf2);
        }
    }
}

