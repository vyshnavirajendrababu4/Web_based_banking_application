using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class TransferControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly Mock<ICurrentUser> _mockUser;
        private readonly TransferService _service;

        public TransferControllerTest()
        {
            // In-memory EF setup (ignore transaction warning)
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            _context.Database.EnsureCreated();

            // Mock user
            _mockUser = new Mock<ICurrentUser>();
            _mockUser.Setup(u => u.CustomerID).Returns(2100);

            // Real service (avoid Moq non-virtual method issue)
            _service = new TransferService(_context, _mockUser.Object);

            // Seed minimal data
            var account1 = new Account { AccountNumber = 1001, CustomerID = 2100, Balance = 1000m };
            var account2 = new Account { AccountNumber = 1002, CustomerID = 2100, Balance = 500m };
            var external = new Account { AccountNumber = 2001, CustomerID = 2200, Balance = 300m };
            _context.Account.AddRange(account1, account2, external);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        //        GET /Transfer

        [Theory]
        [InlineData(null, "Home", "Index")]    // user not logged in
        [InlineData(9999, "Login", "Dashboard")] // user with no accounts
        [InlineData(2100, null, null)]          // valid user → View
        public async Task Transfer_Get_VariousUsers_ReturnsExpectedResult(
            int? customerId, string expectedController, string expectedAction)
        {
            // Arrange
            _mockUser.Setup(u => u.CustomerID).Returns(customerId);
            var controller = new TransferController(_context, _service, _mockUser.Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            // Act
            var result = await controller.Transfer();
            // Assert
            if (expectedController != null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expectedAction, redirect.ActionName);
                Assert.Equal(expectedController, redirect.ControllerName);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                var model = Assert.IsType<TransferViewModel>(view.Model);
                Assert.Equal(1001, model.FromAccountNumber);
                Assert.NotNull(view.ViewData["FromAccounts"]);
                Assert.NotNull(view.ViewData["ToAccounts"]);
            }
        }

        //       POST /Transfer
        [Fact]
        public async Task Transfer_Post_InvalidModel_ReturnsViewWithErrors()
        {
            // Arrange
            var controller = new TransferController(_context, _service, _mockUser.Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            controller.ModelState.AddModelError("Amount", "Required");

            var vm = new TransferViewModel
            {
                FromAccountNumber = 1001,
                ToAccountNumber = 2001,
                Amount = 0,
                Comment = "Invalid"
            };
            // Act
            var result = await controller.Transfer(vm, step: null);
            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal(vm, view.Model);
            Assert.True(controller.ModelState.ErrorCount > 0);
        }

        [Theory]
        // Success case
        [InlineData(1001, 2001, 100, true, false, false)]
        // Insufficient funds
        [InlineData(1001, 2001, 2000, false, true, false)]
        // Same source/dest
        [InlineData(1001, 1001, 100, false, true, true)]
        public async Task Transfer_Post_Confirm_VariousCases_ReturnsExpectedResults(
            int fromAcc, int toAcc, decimal amount,
            bool expectSuccess, bool expectError, bool sameAccount)
        {
            // Arrange
            var controller = new TransferController(_context, _service, _mockUser.Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var vm = new TransferViewModel
            {
                FromAccountNumber = fromAcc,
                ToAccountNumber = toAcc,
                Amount = amount,
                Comment = "Test Transfer"
            };
            // Act
            var result = await controller.Transfer(vm, step: "confirm");
            // Assert
            if (expectSuccess)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("Dashboard", redirect.ActionName);
                Assert.Equal("Login", redirect.ControllerName);
            }
            else if (expectError)
            {
                var view = Assert.IsType<ViewResult>(result);
                Assert.Equal(vm, view.Model);
                Assert.True(controller.ModelState.ErrorCount > 0);

                if (sameAccount)
                    Assert.Contains("same", controller.ModelState[string.Empty].Errors.First().ErrorMessage);
                else
                    Assert.Contains("Insufficient", controller.ModelState[string.Empty].Errors.First().ErrorMessage);
            }
        }

        [Fact]
        public async Task Transfer_Post_StepNotConfirm_ShowsConfirmationView()
        {
            // Arrange
            var controller = new TransferController(_context, _service, _mockUser.Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var vm = new TransferViewModel
            {
                FromAccountNumber = 1001,
                ToAccountNumber = 2001,
                Amount = 50,
                Comment = "Preview"
            };
            // Act
            var result = await controller.Transfer(vm, step: "review");
            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal("ConfirmTransfer", view.ViewName);
            Assert.Equal(vm, view.Model);
        }
    }
}
