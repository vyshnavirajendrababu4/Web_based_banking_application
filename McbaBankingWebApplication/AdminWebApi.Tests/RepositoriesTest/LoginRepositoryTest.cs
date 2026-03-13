using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdminWebApi.Tests.RepositoriesTest
{
    public class LoginRepositoryTest
    {
        // Helper to create a clean isolated in-memory DB
        private static McbaBankingContext CreateInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<McbaBankingContext>()
                .UseInMemoryDatabase($"{dbName}_{Guid.NewGuid()}")
                .Options;

            var context = new McbaBankingContext(options);
            context.Database.EnsureDeleted();
            context.Database.EnsureCreated();
            return context;
        }

        // toggles lock prefix based on parameter
        [Theory]
        [InlineData(true)]   // lock
        [InlineData(false)]  // unlock
        public async Task SetLockedAsync_TogglesLockPrefix_BasedOnParameter(bool locked)
        {
            // Arrange 
            var context = CreateInMemoryContext(nameof(SetLockedAsync_TogglesLockPrefix_BasedOnParameter));
            var repo = new LoginRepository(context);

            var originalHash = "abc123";
            var login = new Login
            {
                LoginID = Guid.NewGuid().ToString(),   // non-null PK
                CustomerID = 1,
                PasswordHash = originalHash
            };
            context.Login.Add(login);
            await context.SaveChangesAsync();

            // Act 
            await repo.SetLockedLoginAsync(1, locked);

            // Assert 
            var updated = await context.Login.FirstAsync();
            if (locked)
            {
                Assert.StartsWith("LOCKED:", updated.PasswordHash);
                Assert.EndsWith(originalHash, updated.PasswordHash);
            }
            else
            {
                Assert.Equal(originalHash, updated.PasswordHash);
            }
        }

        // testing if it is already locked it doesnot allow duplicate prefix
        [Fact]
        public async Task SetLockedAsync_WhenAlreadyLocked_DoesNotDuplicatePrefix()
        {
            // Arrange 
            var context = CreateInMemoryContext(nameof(SetLockedAsync_WhenAlreadyLocked_DoesNotDuplicatePrefix));
            var repo = new LoginRepository(context);

            context.Login.Add(new Login
            {
                LoginID = Guid.NewGuid().ToString(),   // non-null PK
                CustomerID = 2,
                PasswordHash = "LOCKED:secret123"
            });
            await context.SaveChangesAsync();

            // Act 
            await repo.SetLockedLoginAsync(2, true);

            // Assert 
            var updated = await context.Login.FirstAsync();
            Assert.Equal("LOCKED:secret123", updated.PasswordHash);
        }

        // already unlocked → no change
        [Fact]
        public async Task SetLockedAsync_WhenAlreadyUnlocked_NoChange()
        {
            // Arrange 
            var context = CreateInMemoryContext(nameof(SetLockedAsync_WhenAlreadyUnlocked_NoChange));
            var repo = new LoginRepository(context);

            var login = new Login
            {
                LoginID = Guid.NewGuid().ToString(),   // non-null PK
                CustomerID = 3,
                PasswordHash = "plainhash"
            };
            context.Login.Add(login);
            await context.SaveChangesAsync();

            // Act 
            await repo.SetLockedLoginAsync(3, false);

            // Assert 
            var updated = await context.Login.FirstAsync();
            Assert.Equal("plainhash", updated.PasswordHash);
        }

        // if no login found it should not throw
        [Fact]
        public async Task SetLockedAsync_WhenLoginNotFound_NoError()
        {
            // Arrange
            var context = CreateInMemoryContext(nameof(SetLockedAsync_WhenLoginNotFound_NoError));
            var repo = new LoginRepository(context);

            // Act & Assert 
            var ex = await Record.ExceptionAsync(() => repo.SetLockedLoginAsync(99, true));
            Assert.Null(ex); // should not throw
        }
    }
}
