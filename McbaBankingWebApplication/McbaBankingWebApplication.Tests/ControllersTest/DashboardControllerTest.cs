using McbaBankingWebApplication.Controllers.Dashboard;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class DashboardControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly int _customerId = 2100;
        private readonly int _account1 = 1001;
        private readonly int _account2 = 1002;

        public DashboardControllerTest()
        {
            // Arrange: configure in-memory DB for test isolation
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            _context.Database.EnsureCreated();

            // Seed a test customer and two accounts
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
                Balance = 500,
                AccountType = AccountType.Saving
            };

            var acc2 = new Account
            {
                AccountNumber = _account2,
                CustomerID = _customerId,
                Balance = 300,
                AccountType = AccountType.Checking
            };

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

        // Helper: create controller with session & tempdata mock
        private DashboardController CreateControllerWithSession(int? customerId)
        {
            var controller = new DashboardController(_context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            // Attach session feature
            var session = new TestSession();
            controller.HttpContext.Features.Set<ISessionFeature>(new SessionFeature { Session = session });
            controller.HttpContext.Session = session;

            // Attach simple TempData dictionary
            controller.TempData = new TempDataDictionary(controller.HttpContext, new TestTempDataProvider());

            // Store CustomerID if valid
            if (customerId != null)
                controller.HttpContext.Session.SetInt32("CustomerID", customerId.Value);

            return controller;
        }

        private class SessionFeature : ISessionFeature
        {
            public ISession Session { get; set; } = default!;
        }

        // GET /Dashboard/Index
        [Theory]
        [InlineData(null, "Login", "Login")]   // Not logged in
        [InlineData(2100, null, "Index")]      // Logged in with valid customer
        public async Task Index_VariousSessions_ReturnsExpectedView(int? customerId, string expectedController, string expectedAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(customerId);

            // Act
            var result = await controller.Index();

            // Assert
            if (customerId == null)
            {
                // Redirect to login page
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expectedAction, redirect.ActionName);
                Assert.Equal(expectedController, redirect.ControllerName);
            }
            else
            {
                // Should render dashboard view with account list
                var view = Assert.IsType<ViewResult>(result);
                var model = Assert.IsAssignableFrom<IEnumerable<Account>>(view.Model);

                Assert.Equal(2, model.Count());  // seeded two accounts
                Assert.All(model, acc => Assert.Equal(_customerId, acc.CustomerID));
            }
        }

        // GET /Dashboard/Index with no accounts
        [Fact]
        public async Task Index_NoAccounts_ReturnsEmptyListView()
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId + 1); // no seeded accounts
            var newCustomer = new Customer { CustomerID = _customerId + 1, Name = "Empty User" };
            _context.Customer.Add(newCustomer);
            _context.SaveChanges();

            // Act
            var result = await controller.Index();

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Account>>(view.Model);
            Assert.Empty(model);
        }
    }
}
