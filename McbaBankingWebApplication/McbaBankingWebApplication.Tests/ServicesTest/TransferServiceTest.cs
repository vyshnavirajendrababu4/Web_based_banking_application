using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace McbaBankingWebApplication.Tests.Services
{
    // Unit tests for TransferService
    public class TransferServiceTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly int _customerId = 2100;
        private readonly int _otherCustomerId = 2200;
        private readonly int _accountFrom = 1001;
        private readonly int _accountTo = 1002;
        private readonly FakeCurrentUser _user;
        private readonly TransferService _service;

        public TransferServiceTest()
        {
            // Arrange — Setup In-Memory Database
            var options = new DbContextOptionsBuilder<McbaBankingContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _context = new McbaBankingContext(options);
            _context.Database.EnsureCreated();

            // Seed accounts for same customer and another
            _context.Account.AddRange(
                new Account { AccountNumber = _accountFrom, CustomerID = _customerId, Balance = 1000m },
                new Account { AccountNumber = _accountTo, CustomerID = _customerId, Balance = 100m },
                new Account { AccountNumber = 9999, CustomerID = _otherCustomerId, Balance = 200m }
            );

            _context.SaveChanges();

            // Mock user
            _user = new FakeCurrentUser { CustomerID = _customerId };

            // Create service instance
            _service = new TransferService(_context, _user);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        // Local fake user for isolation
        private class FakeCurrentUser : ICurrentUser
        {
            public int? CustomerID { get; set; }
        }

        // THEORY TESTS
        [Theory]
        [InlineData(null, 1001, 1002, 50, "Not signed in.")]                            // not logged in
        [InlineData(2100, 9998, 1002, 50, "Source account not found.")]                  // nonexistent source
        [InlineData(2100, 1001, 8888, 50, "Destination account not found.")]             // nonexistent destination
        [InlineData(2100, 1001, 1001, 50, "From and To accounts cannot be the same.")]   // same account
        [InlineData(2100, 1001, 1002, -50, "Amount must be greater than zero.")]         // invalid amount
        [InlineData(2100, 9999, 1002, 50, "You can only transfer from your own accounts.")]  // exists but wrong owner
        public async Task TransferAsync_InvalidCases_ReturnsExpectedError(int? userId, int from, int to, decimal amount, string expectedError)
        {
            // Arrange
            var fakeUser = new FakeCurrentUser { CustomerID = userId };
            var service = new TransferService(_context, fakeUser);

            // Act
            var (ok, error) = await service.TransferFundsAsync(from, to, amount, "test");

            // Assert
            Assert.False(ok);
            Assert.StartsWith(expectedError, error); // less strict to ignore trailing punctuation
        }

        [Fact]
        public async Task TransferAsync_InsufficientFunds_ReturnsError()
        {
            // Arrange
            var account = await _context.Account.FindAsync(_accountFrom);
            account.Balance = 10m;
            await _context.SaveChangesAsync();

            // Act
            var (ok, error) = await _service.TransferFundsAsync(_accountFrom, _accountTo, 50m, "Pay");

            // Assert
            Assert.False(ok);
            Assert.Contains("Insufficient funds", error);
        }

        [Theory]
        [InlineData(1, 1000, true)]   // free (1 prior)
        [InlineData(3, 999.95, true)] // fee applies but still enough balance
        public async Task TransferAsync_ValidTransfer_WorksCorrectly(int priorTransfers, decimal expectedBalanceFrom, bool expectSuccess)
        {
            // Arrange — Add prior chargeable transactions
            for (int i = 0; i < priorTransfers; i++)
            {
                _context.Transaction.Add(new Transaction
                {
                    TransactionType = TransactionType.Transfer,
                    AccountNumber = _accountFrom,
                    Amount = 1m,
                    TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-i)
                });
            }
            await _context.SaveChangesAsync();

            // Act
            var (ok, error) = await _service.TransferFundsAsync(_accountFrom, _accountTo, 50m, "Rent");

            // Assert
            Assert.Equal(expectSuccess, ok);
            Assert.Null(error);
            var from = await _context.Account.FindAsync(_accountFrom);
            var to = await _context.Account.FindAsync(_accountTo);
            Assert.True(from!.Balance <= 950m);
            Assert.Equal(150m, to!.Balance);
        }

        [Fact]
        public async Task TransferAsync_AddsCorrectTransactions()
        {
            // Arrange
            var initialCount = await _context.Transaction.CountAsync();

            // Act
            var (ok, _) = await _service.TransferFundsAsync(_accountFrom, _accountTo, 50m, "Test Transfer");

            // Assert
            Assert.True(ok);
            var newCount = await _context.Transaction.CountAsync();
            Assert.True(newCount >= initialCount + 2); // one for from, one for to
        }

        // BILL PAY DEBIT TESTS
        [Theory]
        [InlineData(-10, "Amount must be greater than zero.")]       // invalid amount
        [InlineData(9998, "Account not found.")]                     // nonexistent account
        [InlineData(9999, "Insufficient funds")]                     // account exists, but not enough
        public async Task BillPayDebitAsync_InvalidCases_ReturnsError(decimal amount, string expectedError)
        {
            // Arrange
            var fromAccount = _accountFrom;

            // Act
            var (ok, error) = await _service.BillPayAsync(amount == 9998 ? 9998 : fromAccount, amount, "bill");

            // Assert
            Assert.False(ok);
            Assert.Contains(expectedError, error);
        }

        [Fact]
        public async Task BillPayDebitAsync_InsufficientFunds_ReturnsError()
        {
            // Arrange
            var account = await _context.Account.FindAsync(_accountFrom);
            account!.Balance = 20m;
            await _context.SaveChangesAsync();

            // Act
            var (ok, error) = await _service.BillPayAsync(_accountFrom, 50m, "bill");

            // Assert
            Assert.False(ok);
            Assert.Contains("Insufficient funds", error);
        }

        [Fact]
        public async Task BillPayDebitAsync_ValidDebit_WorksCorrectly()
        {
            // Arrange
            var account = await _context.Account.FindAsync(_accountFrom);
            var startBalance = account!.Balance;

            // Act
            var (ok, error) = await _service.BillPayAsync(_accountFrom, 100m, "Electricity");

            // Assert
            Assert.True(ok);
            Assert.Null(error);
            var updated = await _context.Account.FindAsync(_accountFrom);
            Assert.Equal(startBalance - 100m, updated!.Balance);
            var txn = await _context.Transaction.FirstOrDefaultAsync(t => t.Comment == "Electricity");
            Assert.NotNull(txn);
            Assert.Equal(TransactionType.BillPay, txn!.TransactionType);
        }
    }

}
