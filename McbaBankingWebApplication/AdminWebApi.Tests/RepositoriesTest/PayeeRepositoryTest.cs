using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace AdminWebApi.Tests.RepositoriesTest
{
    
    // Uses EF Core InMemory provider to simulate a database without real I/O.
    public class PayeeRepositoryTest
    {
        // Helper method to create a fresh in-memory DB for each test
        private static McbaBankingContext CreateInMemoryContext(string dbName)
        {
            var uniqueName = $"{dbName}_{Guid.NewGuid()}";

            var options = new DbContextOptionsBuilder<McbaBankingContext>()
                .UseInMemoryDatabase(databaseName: uniqueName)
                .Options;

            var context = new McbaBankingContext(options);

            // Ensure clean database each time
            context.Database.EnsureDeleted(); 
            context.Database.EnsureCreated();

            return context;
        }

        //  GetAsync() returns null for non-existing ID
        [Fact]
        public async Task GetAsync_ReturnsNull_WhenNotFound()
        {
            // ARRANGE
            var context = CreateInMemoryContext(nameof(GetAsync_ReturnsNull_WhenNotFound));
            var repo = new PayeeRepository(context);

            // ACT
            var result = await repo.GetPayeeDetailsByIdAsync(99);

            // ASSERT
            Assert.Null(result);
        }

        // UpdateAsync() correctly updates and persists changes
        [Fact]
        public async Task UpdateAsync_UpdatesPayeeSuccessfully()
        {
            // ARRANGE
            var context = CreateInMemoryContext(nameof(UpdateAsync_UpdatesPayeeSuccessfully));
            var payee = new Payee { PayeeID = 10, Name = "Old Name", City = "City", Postcode = "2000", Address = "Old Addr", State = "NSW", Phone = "1111" };
            context.Payee.Add(payee);
            await context.SaveChangesAsync();

            var repo = new PayeeRepository(context);

            // ACT
            payee.Name = "New Name";
            await repo.UpdatePayeeDetailsAsync(payee);

            // ASSERT
            var updated = await context.Payee.FindAsync(10);
            Assert.NotNull(updated);
            Assert.Equal("New Name", updated!.Name);
        }
    }
}

