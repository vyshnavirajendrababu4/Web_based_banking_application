using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdminWebApi.Tests.RepositoriesTest
{
    public class BillPayRepositoryTest
    {
     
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

        // GetAsync returns correct data
        [Theory]
        [InlineData(null)]     // get all bill pays
        [InlineData(1)]        // filter by CustomerID 1
        [InlineData(2)]        // filter by CustomerID 2
        public async Task GetAsync_ReturnsCorrectResults(int? customerId)
        {
            // Arrange 
            var context = CreateInMemoryContext(nameof(GetAsync_ReturnsCorrectResults));
            var repo = new BillPayRepository(context);

            // Seed customers & accounts
            var acc1 = new Account { AccountNumber = 100, CustomerID = 1 };
            var acc2 = new Account { AccountNumber = 200, CustomerID = 2 };

            context.Account.AddRange(acc1, acc2);

            // Seed BillPays linked to each account
            var bill1 = new BillPay { BillPayID = 1, Account = acc1, Amount = 50, Status = PaymentStatus.Pending };
            var bill2 = new BillPay { BillPayID = 2, Account = acc2, Amount = 100, Status = PaymentStatus.Failed };
            context.BillPay.AddRange(bill1, bill2);
            await context.SaveChangesAsync();

            // Act 
            var result = await repo.GetBillDetailsAsync(customerId);

            // Assert
            Assert.NotNull(result);

            if (customerId is null)
            {
                // Expect all bills (ordered desc)
                Assert.Equal(2, result.Count);
                Assert.Equal(2, result.First().BillPayID);
            }
            else
            {
                // Expect only bills for given customer
                Assert.All(result, b => Assert.Equal(customerId, b.Account.CustomerID));
            }
        }

        // SetStatusAsync updates existing bill or ignores missing
        [Theory]
        [InlineData(true)]   // bill exists
        [InlineData(false)]  // bill missing
        public async Task SetStatusAsync_UpdatesOrIgnores(bool exists)
        {
            // Arrange 
            var context = CreateInMemoryContext(nameof(SetStatusAsync_UpdatesOrIgnores));
            var repo = new BillPayRepository(context);

            var acc = new Account { AccountNumber = 300, CustomerID = 3 };
            context.Account.Add(acc);

            BillPay? bill = null;
            if (exists)
            {
                bill = new BillPay
                {
                    BillPayID = 99,
                    Account = acc,
                    Amount = 150,
                    Status = PaymentStatus.Pending
                };
                context.BillPay.Add(bill);
            }

            await context.SaveChangesAsync();

            // Act 
            await repo.SetPaymentStatusAsync(99, PaymentStatus.Failed);

            // Assert 
            if (exists)
            {
                var updated = await context.BillPay.FindAsync(99);
                Assert.Equal(PaymentStatus.Failed, updated!.Status);
            }
            else
            {
                // Nothing should crash and no bills should exist
                var count = await context.BillPay.CountAsync();
                Assert.Equal(0, count);
            }
        }

        // GetAsync orders results by descending BillPayID
        [Fact]
        public async Task GetAsync_ReturnsDescendingOrder()
        {
            // Arrange 
            var context = CreateInMemoryContext(nameof(GetAsync_ReturnsDescendingOrder));
            var repo = new BillPayRepository(context);

            var acc = new Account { AccountNumber = 400, CustomerID = 4 };
            context.Account.Add(acc);

            context.BillPay.AddRange(
                new BillPay { BillPayID = 1, Account = acc, Amount = 10 },
                new BillPay { BillPayID = 3, Account = acc, Amount = 30 },
                new BillPay { BillPayID = 2, Account = acc, Amount = 20 }
            );
            await context.SaveChangesAsync();

            //  Act 
            var result = await repo.GetBillDetailsAsync();

            // Assert 
            var orderedIds = result.Select(b => b.BillPayID).ToList();
            Assert.True(orderedIds.SequenceEqual(orderedIds.OrderByDescending(x => x)));
        }
    }
}
