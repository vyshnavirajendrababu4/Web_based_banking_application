using McbaBankingWebApplication.Controllers.MyStatement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class StatementControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly int _customerId = 2100;
        private readonly int _account1 = 1001;
        private readonly int _account2 = 1002;

        public StatementControllerTest()
        {
            // Arrange: configure in-memory DB for isolated test runs
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            _context.Database.EnsureCreated();

            // Seed customer and accounts
            var customer = new Customer
            {
                CustomerID = _customerId,
                Name = "Test User",
                City = "Melbourne",
                State = "VIC",
                Postcode = "3000"
            };

            var acc1 = new Account
            {
                AccountNumber = _account1,
                CustomerID = _customerId,
                Balance = 500
            };
            var acc2 = new Account
            {
                AccountNumber = _account2,
                CustomerID = _customerId,
                Balance = 300
            };

            // Seed transactions for pagination testing
            for (int i = 1; i <= 6; i++)
            {
                _context.Transaction.Add(new Transaction
                {
                    TransactionID = i,
                    TransactionType = TransactionType.Deposit,
                    AccountNumber = _account1,
                    Amount = 10 * i,
                    TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-i)
                });
            }

            _context.Customer.Add(customer);
            _context.Account.AddRange(acc1, acc2);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        // Helper: create controller with an initialized session
        private StatementController CreateControllerWithSession(int? customerId)
        {
            var controller = new StatementController(_context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            // Attach mock session feature
            var session = new TestSession();
            controller.HttpContext.Features.Set<ISessionFeature>(new SessionFeature { Session = session });
            controller.HttpContext.Session = session;

            // Store customer ID if applicable
            if (customerId != null)
                controller.HttpContext.Session.SetInt32(nameof(Customer.CustomerID), customerId.Value);

            return controller;
        }

        // Internal helper for mock session feature simulation
        private class SessionFeature : ISessionFeature
        {
            public ISession Session { get; set; } = default!;
        }

        // TEST: /Statement (Index) - invalid or missing session
        [Theory]
        [InlineData(null, null, "Login", "Login")]     // not logged in
        [InlineData(9999, null, "Login", "Dashboard")] // customer with no accounts
        public async Task Index_InvalidSessions_Redirects(int? sessionCustomer, int? accountNumber, string expectedCtrl, string expectedAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(sessionCustomer);

            // Act
            var result = await controller.Index(accountNumber);

            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(expectedAction, redirect.ActionName);
            Assert.Equal(expectedCtrl, redirect.ControllerName);
        }

        // TEST: /Statement (Index) - valid session shows view
        [Theory]
        [InlineData(null)]   // no account selected
        [InlineData(1001)]   // specific account selected
        public async Task Index_ValidSession_ReturnsStatementView(int? accountNumber)
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            // Act
            var result = await controller.Index(accountNumber);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal("Statement", view.ViewName);

            // Validate ViewBag content and pagination values
            Assert.NotNull(controller.ViewBag.Accounts);
            Assert.NotNull(controller.ViewBag.Transactions);
            Assert.NotNull(controller.ViewBag.SelectedAccount);
            Assert.True(controller.ViewBag.TotalPages >= 2);
            Assert.Equal(1, controller.ViewBag.CurrentPage);
        }

        // TEST: /Statement (Index) - invalid account number
        [Fact]
        public async Task Index_InvalidAccount_RedirectsToIndex()
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            // Act
            var result = await controller.Index(9999);

            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
        }

        // TEST: /Statement (Index) - pagination correctness
        [Theory]
        [InlineData(1, 4)]  // page 1 -> 4 transactions
        [InlineData(2, 2)]  // page 2 -> 2 transactions
        public async Task Index_Pagination_WorksCorrectly(int page, int expectedCount)
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            // Act
            var result = await controller.Index(_account1, page);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            var transactions = controller.ViewBag.Transactions as List<Transaction>;
            Assert.Equal(expectedCount, transactions!.Count);
        }

        // TEST: /Statement/Print - handles multiple scenarios
        [Theory]
        [InlineData(null, "Login", "Login")]   // not logged in
        [InlineData(9999, null, null)]         // invalid account
        [InlineData(1001, null, null)]         // valid account
        public async Task Print_VariousScenarios_ReturnsExpected(int? accountNumber, string expCtrl, string expAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            // Special case: no session
            if (accountNumber == null)
                controller = CreateControllerWithSession(null);

            // Act
            var result = await controller.Print(accountNumber ?? _account1);

            // Assert
            if (expCtrl != null)
            {
                // Not logged in -> redirect
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expAction, redirect.ActionName);
                Assert.Equal(expCtrl, redirect.ControllerName);
            }
            else if (accountNumber == 9999)
            {
                // Invalid account -> redirect to Index
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("Index", redirect.ActionName);
            }
            else
            {
                // Valid account -> print view
                var view = Assert.IsType<ViewResult>(result);
                Assert.Equal("PrintStatement", view.ViewName);
                var model = Assert.IsType<Account>(view.Model);
                Assert.Equal(_account1, model.AccountNumber);
            }
        }
    }
}
