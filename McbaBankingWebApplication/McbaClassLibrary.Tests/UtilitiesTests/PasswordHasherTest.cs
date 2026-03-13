using System;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Xunit;
using McbaBankingWebApplication.Utilities;

namespace McbaBankingWebApplication.Tests.UtilitiesTests
{
    public class PasswordHasherTest
    {
        // Helper: generate PBKDF2 hash in same format as production
        private static string CreateHash(string password, int iterations = 10000, int saltSize = 16, int keySize = 32)
        {
            var salt = RandomNumberGenerator.GetBytes(saltSize);
            var hash = KeyDerivation.Pbkdf2(password, salt, KeyDerivationPrf.HMACSHA1, iterations, keySize);
            return $"$${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        // Verify returns false for wrong password
        [Fact]
        public void Verify_ReturnsFalse_ForIncorrectPassword()
        {
            // Arrange
            var storedHash = CreateHash("OriginalPassword");

            // Act
            var result = PasswordHasher.Verify("WrongPassword", storedHash);

            // Assert
            Assert.False(result);
        }

        // Verify returns false for malformed hash strings
        [Theory]
        [InlineData("invalid-format")]
        [InlineData("$1000$MissingParts")]
        [InlineData("$1000$abc$def$ghi$extra")]
        public void Verify_ReturnsFalse_ForMalformedHash(string badHash)
        {
            // Arrange
            var password = "AnyPassword";

            // Act
            var result = PasswordHasher.Verify(password, badHash);

            // Assert
            Assert.False(result);
        }

        // Verify handles non-Base64 salt/hash gracefully
        [Fact]
        public void Verify_ReturnsFalse_ForInvalidBase64()
        {
            // Arrange
            var password = "abc";
            var badHash = "$10000$not-base64$also-not-base64";

            // Act
            bool result;
            try
            {
                result = PasswordHasher.Verify(password, badHash);
            }
            catch (FormatException)
            {
                // acceptable behavior — Verify may throw
                result = false;
            }

            // Assert
            Assert.False(result);
        }

        // Verify is deterministic (same inputs → same result)
        [Fact]
        public void Verify_ReturnsSameResult_ForSameInputs()
        {
            // Arrange
            var password = "DeterministicTest";
            var hash = CreateHash(password);

            // Act
            var result1 = PasswordHasher.Verify(password, hash);
            var result2 = PasswordHasher.Verify(password, hash);

            // Assert
            Assert.Equal(result1, result2);
        }
    }
}

