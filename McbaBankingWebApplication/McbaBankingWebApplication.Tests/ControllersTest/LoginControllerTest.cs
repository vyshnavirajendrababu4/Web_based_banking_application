using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using McbaBankingWebApplication.Controllers;


namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class LoginControllerTests : IDisposable
    {
        private readonly McbaBankingContext _context;

        public LoginControllerTests()
        {
            // In-memory SQLite setup for isolated tests
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase("TestDb")
                    .Options);

            _context.Database.EnsureCreated();

            // Seed minimal login + customer data
            var customer = new Customer
            {
                CustomerID = 2100,
                Name = "Matthew Bolger"
            };

            var login = new Login
            {
                LoginID = "12345678",
                CustomerID = 2100,
                PasswordHash = new SimpleHashing.Net.SimpleHash().Compute("abc123")
            };

            _context.Customer.Add(customer);
            _context.Login.Add(login);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        [Theory]
        [InlineData("wrongID", "wrongPassword", "wrongID", "Login")]       // invalid credentials
        [InlineData("12345678", "", "12345678", "Login")]                  // empty password
        [InlineData("12345678", null, "12345678", "Login")]                // null password
        [InlineData("12345678", "abc123", "12345678", "Dashboard")]        // valid credentials
        public async Task Index_VariousCredentials_ReturnsExpectedResult(
        string loginID, string password, string expectedLoginID, string expectedViewOrRedirect)
        {
            // Arrange
            var controller = new LoginController(_context);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            controller.HttpContext.Session = new TestSession();

            // Act
            var result = await controller.Index(loginID, password);

            // Assert
            if (expectedViewOrRedirect == "Login")
            {
                var viewResult = Assert.IsType<ViewResult>(result);
                var model = Assert.IsType<Login>(viewResult.Model);

                Assert.Equal("Login", viewResult.ViewName);
                Assert.Equal(expectedLoginID, model.LoginID);
                Assert.True(controller.ModelState.ContainsKey("LoginFailed"));
                Assert.Equal("Invalid Login ID or Password.",
                    controller.ModelState["LoginFailed"].Errors.First().ErrorMessage);
            }
            else if (expectedViewOrRedirect == "Dashboard")
            {
                var redirectResult = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("Dashboard", redirectResult.ActionName);
            }
        }

        [Theory]
        [InlineData(null, false, "Index")]        // no session
        [InlineData(99, false, "Index")]          // customer not found
        [InlineData(2200, true, "DashboardView")] // valid customer (we'll check ViewResult)
        public async Task Dashboard_VariousSessionStates_ReturnsExpectedResult(int? sessionCustomerId, bool seedCustomer, string expectedOutcome)
        {
            // Arrange
            var controller = new LoginController(_context);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            controller.HttpContext.Session = new TestSession();

            // Seed customer only if required
            if (seedCustomer)
            {
                var customer = new Customer { CustomerID = 2200, Name = "Rodney Cocker" };
                _context.Customer.Add(customer);
                _context.SaveChanges();
            }

            // Set session value if provided
            if (sessionCustomerId != null)
                controller.HttpContext.Session.SetInt32(nameof(Customer.CustomerID), sessionCustomerId.Value);

            // Act
            var result = await controller.Dashboard();

            // Assert
            if (expectedOutcome == "Index")
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("Index", redirect.ActionName);
            }
            else
            {
                var viewResult = Assert.IsType<ViewResult>(result);
                var model = Assert.IsType<Customer>(viewResult.Model);
                Assert.Equal(2200, model.CustomerID);
                Assert.Equal("Rodney Cocker", model.Name);
            }
        }

        [Fact]
        public void Logout_ClearsSessionAndRedirectsToLogin()
        {
            // Arrange
            var controller = new LoginController(_context);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            controller.HttpContext.Session = new TestSession();

            // Put something into session
            controller.HttpContext.Session.SetString("RandomKey", "RandomValue");

            // Act
            var result = controller.Logout();

            // Assert
            Assert.IsType<RedirectToActionResult>(result);
            var redirect = (RedirectToActionResult)result;
            Assert.Equal("Login", redirect.ActionName);
            Assert.Equal("Login", redirect.ControllerName);

            // Ensure session is cleared
            Assert.Empty(controller.HttpContext.Session.Keys);
        }

    }

    // a fake session implementation
    public class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _sessionStorage = new();

        public bool IsAvailable => true;
        public string Id => Guid.NewGuid().ToString();
        public IEnumerable<string> Keys => _sessionStorage.Keys;

        public void Clear() => _sessionStorage.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Remove(string key) => _sessionStorage.Remove(key);
        public void Set(string key, byte[] value) => _sessionStorage[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _sessionStorage.TryGetValue(key, out value);
    }
}
