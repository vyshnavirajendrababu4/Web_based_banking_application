using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class WithdrawControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly Mock<WithdrawService> _mockService;
        private readonly Mock<ICurrentUser> _mockUser;

        public WithdrawControllerTest()
        {
            // Create a unique in-memory DB for isolation
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            _context.Database.EnsureCreated();

            // Initialize mocks in the order
            _mockUser = new Mock<ICurrentUser>();                           
            _mockService = new Mock<WithdrawService>(_context, _mockUser.Object);

           
        }


        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        //GET -> covers no user / no accounts / valid user
       [Theory]
        [InlineData(null, 0, "Home", "Index")]          // no user
        [InlineData(9999, 0, "Login", "Dashboard")]     // user logged in but no accounts
        [InlineData(2100, 2, null, null)]               // valid user with 2 accounts → view result
        public async Task Withdraw_Get_VariousScenarios_ReturnsExpectedResult(int? userId, int accountCount, string expectedController, string expectedAction)
        {
            // Arrange
            _mockUser.Setup(u => u.CustomerID).Returns(userId);

            if (accountCount > 0 && userId.HasValue)
            {
                for (int i = 1; i <= accountCount; i++)
                    _context.Account.Add(new Account { AccountNumber = 1000 + i, CustomerID = userId.Value });
                _context.SaveChanges();
            }

            var controller = new WithdrawController(_context, _mockService.Object, _mockUser.Object);

            // Act
            var result = await controller.Withdraw();

            // Assert
            if (expectedController is not null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expectedAction, redirect.ActionName);
                Assert.Equal(expectedController, redirect.ControllerName);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                var model = Assert.IsType<WithdrawViewModel>(view.Model);
                Assert.Equal(1001, model.AccountNumber); // first account selected
                Assert.NotNull(view.ViewData["Accounts"]);
            }
        }

        // POST -> invalid model state should re-render view
        [Fact]
        public async Task Withdraw_Post_InvalidModel_ReturnsView()
        {
            // Arrange
            _mockUser.Setup(u => u.CustomerID).Returns(2100);
            _context.Account.Add(new Account { AccountNumber = 1001, CustomerID = 2100 });
            _context.SaveChanges();

            var controller = new WithdrawController(_context, _mockService.Object, _mockUser.Object);
            controller.ModelState.AddModelError("Amount", "Required");

            var vm = new WithdrawViewModel { AccountNumber = 1001, Amount = 0 };

            // Act
            var result = await controller.Withdraw(vm, step: null);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal(vm, view.Model);
        }

        // POST -> step != confirm → returns confirmation view
        [Fact]
        public async Task Withdraw_Post_StepNotConfirm_ReturnsConfirmView()
        {
            // Arrange
            _mockUser.Setup(u => u.CustomerID).Returns(2100);
            _context.Account.Add(new Account { AccountNumber = 1001, CustomerID = 2100 });
            _context.SaveChanges();

            var controller = new WithdrawController(_context, _mockService.Object, _mockUser.Object);
            var vm = new WithdrawViewModel { AccountNumber = 1001, Amount = 100, Comment = "Test" };

            // Act
            var result = await controller.Withdraw(vm, step: "preview");

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal("ConfirmWithdraw", view.ViewName);
            Assert.Equal(vm, view.Model);
        }

        // POST (confirm) → covers withdraw fail & success
        [Theory]
        [InlineData(100, true)]    // enough balance → success
        [InlineData(2000, false)]  // too high → insufficient funds
        public async Task Withdraw_Post_Confirm_RealService_WorksAsExpected(decimal amount, bool expectSuccess)
        {
            // Arrange
            _mockUser.Setup(u => u.CustomerID).Returns(2100);

            var account = new Account { AccountNumber = 1001, CustomerID = 2100, Balance = 1000m };
            _context.Account.Add(account);
            _context.SaveChanges();

            var service = new WithdrawService(_context, _mockUser.Object);
            var controller = new WithdrawController(_context, service, _mockUser.Object);

            var vm = new WithdrawViewModel { AccountNumber = 1001, Amount = amount, Comment = "Test" };

            // Act
            var result = await controller.Withdraw(vm, step: "confirm");

            // Assert
            if (expectSuccess)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("Dashboard", redirect.ActionName);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                Assert.Equal(vm, view.Model);
                Assert.True(controller.ModelState.ErrorCount > 0);
                Assert.Contains("Insufficient", controller.ModelState[string.Empty].Errors.First().ErrorMessage);
            }
        }
    }
}


