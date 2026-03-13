using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Moq;
using Xunit;

namespace AdminPortalWebsite.Tests.ControllersTest
{
    public class AccountControllerTest
    {
        // Helper: controller with proper MVC + mock auth
        private (AccountController controller, Mock<IAuthenticationService> mockAuth) CreateController(
            string adminUser = "admin",
            string adminPass = "password")
        {
            // arrange configuration 
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    { "AdminCredentials:Username", adminUser },
                    { "AdminCredentials:Password", adminPass }
                })
                .Build();

            // mock authentication service
            var mockAuth = new Mock<IAuthenticationService>();
            mockAuth.Setup(a => a.SignInAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<AuthenticationProperties>()))
                .Returns(Task.CompletedTask);
            mockAuth.Setup(a => a.SignOutAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<AuthenticationProperties>()))
                .Returns(Task.CompletedTask);

            // MVC + Auth service provider
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddMvc(); // Registers all MVC internals (TempDataSerializer, UrlHelperFactory, etc.)
            services.AddSingleton<IAuthenticationService>(mockAuth.Object);
            var provider = services.BuildServiceProvider();

            // HttpContext + Controller
            var httpContext = new DefaultHttpContext
            {
                RequestServices = provider
            };

            var controller = new AccountController(cfg)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };

            // manually attach a valid UrlHelper (for RedirectToAction)
            controller.Url = new UrlHelper(new ActionContext
            {
                HttpContext = httpContext,
                RouteData = new Microsoft.AspNetCore.Routing.RouteData(),
                ActionDescriptor = new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor()
            });

            return (controller, mockAuth);
        }

        // FACT: GET /Login returns ViewResult
        [Fact]
        public void Login_Get_ReturnsView()
        {
            // Arrange
            var (controller, _) = CreateController();

            // Act
            var result = controller.Login();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        // Valid and invalid login attempts
        [Theory]
        [InlineData("admin", "admin", true)]
        [InlineData("admin", "wrong", false)]
        [InlineData("wrong", "password", false)]
        [InlineData("", "", false)]
        [InlineData(null, null, false)]
        public async Task Login_Post_HandlesVariousCredentials(string? username, string? password, bool isValid)
        {
            // Arrange
            var (controller, mockAuth) = CreateController();

            // Act
            var vm = new LoginViewModel
            {
                Username = username ?? "",
                Password = password ?? ""
            };
            var result = await controller.Login(vm);


            // Assert
            if (isValid)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal("Index", redirect.ActionName);
                Assert.Equal("Home", redirect.ControllerName);

                mockAuth.Verify(a => a.SignInAsync(
                    It.IsAny<HttpContext>(),
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<AuthenticationProperties>()),
                    Times.Once);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                Assert.True(controller.ModelState.ContainsKey(string.Empty));
                var error = controller.ModelState[string.Empty].Errors.First().ErrorMessage;
                Assert.Equal("Invalid username or password.", error);
            }
        }

        // Logout signs out and redirects to Login
        [Fact]
        public async Task Logout_Post_SignsOut_AndRedirectsToLogin()
        {
            // Arrange
            var (controller, mockAuth) = CreateController();

            // Act
            var result = await controller.Logout();

            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(AccountController.Login), redirect.ActionName);

            mockAuth.Verify(a => a.SignOutAsync(
                It.IsAny<HttpContext>(),
                CookieAuthenticationDefaults.AuthenticationScheme,
                It.IsAny<AuthenticationProperties>()),
                Times.Once);
        }
    }
}
