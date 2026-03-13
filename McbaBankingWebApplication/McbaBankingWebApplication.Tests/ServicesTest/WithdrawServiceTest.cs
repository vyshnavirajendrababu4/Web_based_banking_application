using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Microsoft.EntityFrameworkCore.Diagnostics;


namespace McbaBankingWebApplication.Tests.Services
{
 
    public class WithdrawServiceTest
    {
        private readonly McbaBankingContext _context;
        private readonly int _customerId = 2001;
        private readonly int _accountNumber = 1234;
        private readonly FakeCurrentUser _user;
        private readonly WithdrawService _service;

        public WithdrawServiceTest()
        {
            // Arrange: fresh in-memory database
            var options = new DbContextOptionsBuilder<McbaBankingContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _context = new McbaBankingContext(options);
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            // Seed base data
            var customer = new Customer { CustomerID = _customerId, Name = "Withdraw Tester" };
            var account = new Account { AccountNumber = _accountNumber, CustomerID = _customerId, Balance = 100m };
            _context.Customer.Add(customer);
            _context.Account.Add(account);
            _context.SaveChanges();

            _user = new FakeCurrentUser { CustomerID = _customerId };
            _service = new WithdrawService(_context, _user);
        }

        // Theory to combine multiple invalid scenarios
        [Theory]
        [InlineData(null, 50, "Not signed in.")]
        [InlineData(9999, 50, "Account not found.")]
        [InlineData(1234, -5, "Amount must be greater than zero.")]
        public async Task WithdrawAsync_InvalidCases_ReturnsExpectedError(int? acct, decimal amt, string expected)
        {
            // Arrange
            var user = acct == null ? new FakeCurrentUser { CustomerID = null } : _user;
            var service = new WithdrawService(_context, user);

            // Act
            var (ok, error) = await service.WithdrawFundsAync(acct ?? _accountNumber, amt, "test");

            // Assert
            Assert.False(ok);
            Assert.Contains(expected, error);
        }

        [Fact]
        public async Task WithdrawAsync_WrongUser_ReturnsError()
        {
            // Arrange
            var otherUser = new FakeCurrentUser { CustomerID = 9999 };
            var service = new WithdrawService(_context, otherUser);

            // Act
            var (ok, error) = await service.WithdrawFundsAync(_accountNumber, 10m, "Oops");

            // Assert
            Assert.False(ok);
            Assert.Contains("your own accounts", error);
        }

        [Fact]
        public async Task WithdrawAsync_InsufficientFunds_ReturnsError()
        {
            // Arrange
            var amount = 9999m;

            // Act
            var (ok, error) = await _service.WithdrawFundsAync(_accountNumber, amount, "Too much");

            // Assert
            Assert.False(ok);
            Assert.Contains("Insufficient funds", error);
        }

        [Fact]
        public async Task WithdrawAsync_FirstTwoWithdraws_AreFree()
        {
            // Arrange
            var initialBalance = _context.Account.Find(_accountNumber)!.Balance;

            // Act
            var (ok1, err1) = await _service.WithdrawFundsAync(_accountNumber, 10m, "First");
            var (ok2, err2) = await _service.WithdrawFundsAync(_accountNumber, 10m, "Second");

            // Assert
            Assert.True(ok1);
            Assert.True(ok2);
            var finalBalance = _context.Account.Find(_accountNumber)!.Balance;
            var expectedBalance = initialBalance - 20m; // no fees for first two
            Assert.Equal(expectedBalance, finalBalance);
            Assert.Null(err1);
            Assert.Null(err2);
        }

        [Fact]
        public async Task WithdrawAsync_ThirdWithdraw_AppliesFee()
        {
            // Arrange
            // Perform 2 prior withdraws to reach the fee threshold
            await _service.WithdrawFundsAync(_accountNumber, 10m, "W1");
            await _service.WithdrawFundsAync(_accountNumber, 10m, "W2");

            var initialBalance = _context.Account.Find(_accountNumber)!.Balance;

            // Act
            var (ok, error) = await _service.WithdrawFundsAync(_accountNumber, 10m, "W3");

            // Assert
            Assert.True(ok);
            Assert.Null(error);
            var finalBalance = _context.Account.Find(_accountNumber)!.Balance;

            // 10 + 0.01 = 10.01 deducted
            Assert.Equal(initialBalance - 10.01m, finalBalance);

            // Confirm a ServiceCharge transaction was logged
            var hasFeeTxn = await _context.Transaction.AnyAsync(t =>
                t.TransactionType == TransactionType.ServiceCharge &&
                t.Comment == "ATM Withdraw Fee");
            Assert.True(hasFeeTxn);
        }

        [Fact]
        public async Task WithdrawAsync_RecordsTransactionsCorrectly()
        {
            // Arrange
            var amount = 25m;
            var comment = "ATM cash out";

            // Act
            var (ok, error) = await _service.WithdrawFundsAync(_accountNumber, amount, comment);

            // Assert
            Assert.True(ok);
            Assert.Null(error);

            var txn = await _context.Transaction.FirstOrDefaultAsync(t =>
                t.AccountNumber == _accountNumber &&
                t.TransactionType == TransactionType.Withdraw);

            Assert.NotNull(txn);
            Assert.Equal(amount, txn!.Amount);
            Assert.Equal(comment, txn.Comment);
        }
    }

    //FakeCurrentUser helper for testing ICurrentUser-based services
    public class FakeCurrentUser : ICurrentUser
    {
        public int? CustomerID { get; set; }
    }


}
