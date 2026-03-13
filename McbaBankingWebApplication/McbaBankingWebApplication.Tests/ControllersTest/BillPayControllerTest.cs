using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class BillPayControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly FakeCurrentUser _user;
        private readonly TransferService _transferService;
        private readonly int _customerId = 2100;
        private readonly int _account1 = 1001;

        public BillPayControllerTest()
        {
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString()) // unique db per test run
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            // Full reset to ensure a clean start
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            // Seed baseline data safely
            var customer = new Customer { CustomerID = _customerId, Name = "Test User" };
            var account = new Account
            {
                AccountNumber = _account1,
                CustomerID = _customerId,
                Balance = 500,
                AccountType = AccountType.Checking
            };
            var payee = new Payee { Name = "Electric Co." };

            _context.Customer.Add(customer);
            _context.Account.Add(account);
            _context.Payee.Add(payee);
            _context.SaveChanges();

            _user = new FakeCurrentUser { CustomerID = _customerId };
            _transferService = new TransferService(_context, _user);
        }


        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        // creates controller with session and TempData
        private BillPayController CreateController()
        {
            var controller = new BillPayController(_context, _user, _transferService)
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
            return controller;
        }

        private class SessionFeature : ISessionFeature
        {
            public ISession Session { get; set; } = default!;
        }

        // GET /BillPay
        [Theory]
        [InlineData(null, "Home", "Index")]     // user not logged in
        [InlineData(2100, null, null)]          // valid user
        public async Task BillPay_Get_ReturnsExpected(int? fakeUser, string expectedCtrl, string expectedAction)
        {
            // Arrange
            _user.CustomerID = fakeUser;
            var controller = CreateController();

            // Act
            var result = await controller.BillPay();

            // Assert
            if (fakeUser is null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expectedCtrl, redirect.ControllerName);
                Assert.Equal(expectedAction, redirect.ActionName);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                var model = Assert.IsAssignableFrom<IEnumerable<BillPay>>(view.Model);
                Assert.Empty(model); // seeded account, no BillPays yet
            }
        }

        // GET /AddBillPay
        [Theory]
        [InlineData(null, "Home", "Index")]
        [InlineData(2100, null, null)]
        public async Task AddBillPay_Get_ReturnsExpected(int? fakeUser, string expectedCtrl, string expectedAction)
        {
            // Arrange
            _user.CustomerID = fakeUser;
            var controller = CreateController();

            // Act
            var result = await controller.AddBillPay();

            // Assert
            if (fakeUser is null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expectedCtrl, redirect.ControllerName);
                Assert.Equal(expectedAction, redirect.ActionName);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                var model = Assert.IsType<BillPayCreateViewModel>(view.Model);
                Assert.Equal(BillPayPeriod.OneOff, model.Period);
                Assert.NotNull(controller.ViewBag.Accounts);
                Assert.NotNull(controller.ViewBag.Payees);
            }
        }

        // TEST 3: POST /AddBillPay (invalid ModelState)
        [Fact]
        public async Task AddBillPay_Post_InvalidModelState_RedisplaysView()
        {
            // Arrange
            var controller = CreateController();
            controller.ModelState.AddModelError("Amount", "Required");
            var vm = new BillPayCreateViewModel
            {
                AccountNumber = _account1,
                PayeeID = 1,
                Amount = 0,
                Period = BillPayPeriod.OneOff
            };

            // Act
            var result = await controller.AddBillPay(vm);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal(vm, view.Model);
            Assert.NotNull(controller.ViewBag.Accounts);
        }

        // POST /AddBillPay (invalid account)
        [Fact]
        public async Task AddBillPay_Post_InvalidAccount_AddsError()
        {
            // Arrange
            var controller = CreateController();
            var vm = new BillPayCreateViewModel
            {
                AccountNumber = 9999, 
                PayeeID = 1,
                Amount = 50,
                Period = BillPayPeriod.OneOff,
                FirstRunLocal = DateTime.Now
            };

            // Act
            var result = await controller.AddBillPay(vm);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ErrorCount > 0);
        }

        // POST /AddBillPay (valid OneOff + immediate)
        [Fact]
        public async Task AddBillPay_Post_ValidOneOff_SetsSucceeded()
        {
            // Arrange
            var controller = CreateController();
            var vm = new BillPayCreateViewModel
            {
                AccountNumber = _account1,
                PayeeID = 1,
                Amount = 20,
                Period = BillPayPeriod.OneOff,
                FirstRunLocal = DateTime.Now.AddMinutes(-1) // immediate
            };

            // Act
            var result = await controller.AddBillPay(vm);

            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("BillPay", redirect.ActionName);
            var bill = await _context.BillPay.FirstAsync();
            Assert.Equal(PaymentStatus.Succeeded, bill.Status);
        }

        // Pause, Resume, Retry, Cancel
        [Theory]
        [InlineData("Pause", PaymentStatus.Paused)]
        [InlineData("Resume", PaymentStatus.Pending)]
        [InlineData("Retry", PaymentStatus.Pending)]
        public async Task Pause_Resume_Retry_UpdateStatus(string action, PaymentStatus expected)
        {
            // Arrange
            var controller = CreateController();
            var account = await _context.Account.FirstAsync();
            var bill = new BillPay
            {
                BillPayID = 1,
                AccountNumber = account.AccountNumber,
                PayeeID = 1,
                Amount = 30,
                ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
                Period = BillPayPeriod.Monthly,
                Status = PaymentStatus.Pending
            };
            _context.BillPay.Add(bill);
            _context.SaveChanges();

            // Act
            IActionResult result = action switch
            {
                "Pause" => await controller.Pause(bill.BillPayID),
                "Resume" => await controller.Resume(bill.BillPayID),
                "Retry" => await controller.Retry(bill.BillPayID),
                _ => throw new ArgumentOutOfRangeException()
            };

            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("BillPay", redirect.ActionName);
            var updated = await _context.BillPay.FindAsync(bill.BillPayID);
            Assert.Equal(expected, updated!.Status);
        }

        [Fact]
        public async Task Cancel_RemovesBillPayFromDb()
        {
            // Arrange
            var controller = CreateController();
            var bill = new BillPay
            {
                BillPayID = 99,
                AccountNumber = _account1,
                PayeeID = 1,
                Amount = 40,
                ScheduleTimeUtc = DateTime.UtcNow,
                Period = BillPayPeriod.OneOff,
                Status = PaymentStatus.Pending
            };
            _context.BillPay.Add(bill);
            _context.SaveChanges();

            // Act
            var result = await controller.Cancel(bill.BillPayID);

            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("BillPay", redirect.ActionName);
            Assert.Null(await _context.BillPay.FindAsync(bill.BillPayID));
        }
    }
    public class FakeCurrentUser : ICurrentUser
    {
        public int? CustomerID { get; set; }
    }
}

