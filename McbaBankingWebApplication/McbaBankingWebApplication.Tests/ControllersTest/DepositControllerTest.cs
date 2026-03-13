using McbaBankingWebApplication.Controllers;
using McbaBankingWebApplication.ViewModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class DepositControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly int _customerId = 2100;
        private readonly int _account1 = 1001;

        public DepositControllerTest()
        {
            // Arrange: in-memory database
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            _context.Database.EnsureCreated();

            var customer = new Customer
            {
                CustomerID = _customerId,
                Name = "Test User"
            };

            var account = new Account
            {
                AccountNumber = _account1,
                CustomerID = _customerId,
                AccountType = AccountType.Saving,
                Balance = 100
            };

            _context.Customer.Add(customer);
            _context.Account.Add(account);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        // Helper for mock controller with session
        private DepositController CreateControllerWithSession(int? customerId)
        {
            var controller = new DepositController(_context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            var session = new TestSession();
            controller.HttpContext.Features.Set<ISessionFeature>(new SessionFeature { Session = session });
            controller.HttpContext.Session = session;

            controller.TempData = new TempDataDictionary(controller.HttpContext, new TestTempDataProvider());

            if (customerId != null)
                controller.HttpContext.Session.SetInt32(nameof(Customer.CustomerID), customerId.Value);

            return controller;
        }

        private class SessionFeature : ISessionFeature
        {
            public ISession Session { get; set; } = default!;
        }

        // GET /Deposit/Deposit
        [Theory]
        [InlineData(null, "Login", "Login")] // not logged in
        [InlineData(2100, null, null)]       // valid session
        public async Task Deposit_Get_ReturnsExpectedView(int? customerId, string? expectedCtrl, string? expectedAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(customerId);
            // Act
            var result = await controller.Deposit();
            // Assert
            if (customerId == null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expectedAction, redirect.ActionName);
                Assert.Equal(expectedCtrl, redirect.ControllerName);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                Assert.NotNull(view.Model);
                var model = Assert.IsType<DepositViewModel>(view.Model);
                Assert.Equal(_account1, model.AccountNumber);
            }
        }

        // POST /Deposit (testing the expected with invalid input)
        [Fact]
        public async Task Deposit_Post_InvalidInput_RedisplaysForm()
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            var vm = new DepositViewModel
            {
                AccountNumber = 0,
                Amount = -10,
                Comment = "Invalid"
            };
            // Act
            var result = await controller.Deposit(vm, null);
            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.IsType<DepositViewModel>(view.Model);
            Assert.False(controller.ModelState.IsValid);
            Assert.True(controller.ModelState.ContainsKey("AccountNumber"));
            Assert.True(controller.ModelState.ContainsKey("Amount"));
        }

        // POST /Deposit (when the valid Inputs are given, it should take us to the Confirm view.)
        [Fact]
        public async Task Deposit_Post_ValidInput_ShowsConfirmView()
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            var vm = new DepositViewModel
            {
                AccountNumber = _account1,
                Amount = 50,
                Comment = "Preview step"
            };
            // Act
            var result = await controller.Deposit(vm, null);
            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal("ConfirmDeposit", view.ViewName);
            var model = Assert.IsType<DepositViewModel>(view.Model);
            Assert.Equal(_account1, model.AccountNumber);
            Assert.Equal(50, model.Amount);
        }

        // POST /Deposit (valid input, step = confirm → success)
        [Fact]
        public async Task Deposit_Post_ConfirmStep_UpdatesBalanceAndRedirects()
        {
            // Arrange
            var controller = CreateControllerWithSession(_customerId);

            var vm = new DepositViewModel
            {
                AccountNumber = _account1,
                Amount = 25,
                Comment = "Final confirm"
            };
            // Act
            var result = await controller.Deposit(vm, "confirm");
            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Dashboard", redirect.ActionName);
            Assert.Equal("Login", redirect.ControllerName);

            // Verify DB updated
            var acc = await _context.Account.FindAsync(_account1);
            Assert.Equal(125, acc!.Balance);

            // Verify transaction recorded
            var txn = _context.Transaction.FirstOrDefault(t => t.AccountNumber == _account1);
            Assert.NotNull(txn);
            Assert.Equal(25, txn!.Amount);
            Assert.Equal(TransactionType.Deposit, txn.TransactionType);
        }
    }

    // Simple in-memory TempData provider
    public class TestTempDataProvider : ITempDataProvider
    {
        private readonly Dictionary<string, object> _tempData = new();
        public IDictionary<string, object> LoadTempData(HttpContext context) => _tempData;
        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
            foreach (var kv in values)
                _tempData[kv.Key] = kv.Value;
        }
    }
}
