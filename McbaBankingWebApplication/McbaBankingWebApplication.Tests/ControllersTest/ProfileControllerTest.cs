using McbaBankingWebApplication.Controllers.Profile;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using SimpleHashing.Net;
using Xunit;

namespace McbaBankingWebApplication.Tests.ControllersTest
{
    public class ProfileControllerTest : IDisposable
    {
        private readonly McbaBankingContext _context;
        private readonly ISimpleHash _hasher = new SimpleHash();

        public ProfileControllerTest()
        {
            _context = new McbaBankingContext(
                new DbContextOptionsBuilder<McbaBankingContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options);

            _context.Database.EnsureCreated();

            // Seed a customer + login
            var customer = new Customer
            {
                CustomerID = 2100,
                Name = "Matthew Bolger",
                Address = "123 Test St",
                City = "Melbourne",
                State = "VIC",
                Postcode = "3000",
                Mobile = "0412 345 678"
            };

            var login = new Login
            {
                LoginID = "12345678",
                CustomerID = 2100,
                PasswordHash = _hasher.Compute("abc123")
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

        private ProfileController CreateControllerWithSession(int? customerId)
        {
            var controller = new ProfileController(_context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
            controller.HttpContext.Session = new TestSession();
            if (customerId != null)
                controller.HttpContext.Session.SetInt32(nameof(Customer.CustomerID), customerId.Value);
            return controller;
        }

        // GET: /Profile
        [Theory]
        [InlineData(null, "Login", "Login")]  // no session
        [InlineData(9999, null, null)]        // not found
        [InlineData(2100, null, null)]        // valid
        public async Task Index_VariousUsers_ReturnsExpectedResult(int? customerId, string expCtrl, string expAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(customerId);
            // Act
            var result = await controller.Index();
            // Assert
            if (expCtrl != null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expAction, redirect.ActionName);
                Assert.Equal(expCtrl, redirect.ControllerName);
            }
            else if (customerId == 9999)
            {
                Assert.IsType<NotFoundResult>(result);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                var model = Assert.IsType<Customer>(view.Model);
                Assert.Equal(2100, model.CustomerID);
            }
        }

        // GET: /Profile/Edit
        [Theory]
        [InlineData(null, "Login", "Login")] // not logged in
        [InlineData(9999, null, null)]       // not found
        [InlineData(2100, null, null)]       // valid
        public async Task Edit_Get_VariousUsers_ReturnsExpectedResult(int? customerId, string expCtrl, string expAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(customerId);
            // Act
            var result = await controller.Edit();
            // Assert
            if (expCtrl != null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expAction, redirect.ActionName);
                Assert.Equal(expCtrl, redirect.ControllerName);
            }
            else if (customerId == 9999)
            {
                Assert.IsType<NotFoundResult>(result);
            }
            else
            {
                var view = Assert.IsType<ViewResult>(result);
                Assert.Equal("EditProfile", view.ViewName);
                var model = Assert.IsType<Customer>(view.Model);
                Assert.Equal("Matthew Bolger", model.Name);
            }
        }

        // POST: /Profile/Edit (Theory combining 3 cases)
        [Theory]
        [InlineData(true, 2100, false, "View")]       // Invalid model
        [InlineData(false, 9999, false, "NotFound")]  // Customer not found
        [InlineData(false, 2100, true, "Redirect")]   // Valid update
        public async Task Edit_Post_VariousScenarios_ReturnsExpected(
            bool invalidModel,
            int customerId,
            bool validUpdate,
            string expectedResult)
        {
            // Arrange
            var controller = CreateControllerWithSession(2100);
            controller.TempData = new TempDataDictionary(controller.HttpContext, Mock.Of<ITempDataProvider>());

            if (invalidModel)
                controller.ModelState.AddModelError("Name", "Required");

            var updated = new Customer
            {
                CustomerID = customerId,
                Name = validUpdate ? "Matt Updated" : "",
                City = validUpdate ? "Sydney" : ""
            };
            // Act
            var result = await controller.Edit(updated);
            // Assert
            switch (expectedResult)
            {
                case "View":
                    var view = Assert.IsType<ViewResult>(result);
                    Assert.Equal("EditProfile", view.ViewName);
                    Assert.Equal(updated, view.Model);
                    break;

                case "NotFound":
                    Assert.IsType<NotFoundResult>(result);
                    break;

                case "Redirect":
                    var redirect = Assert.IsType<RedirectToActionResult>(result);
                    Assert.Equal("Index", redirect.ActionName);
                    Assert.Equal("Profile updated successfully.", controller.TempData["Message"]);

                    var dbCustomer = await _context.Customer.FindAsync(2100);
                    Assert.Equal("Matt Updated", dbCustomer.Name);
                    Assert.Equal("Sydney", dbCustomer.City);
                    break;
            }
        }

        // GET: /Profile/ChangePassword
        [Fact]
        public void ChangePassword_Get_ReturnsView()
        {
            var controller = CreateControllerWithSession(2100);
            var result = controller.ChangePassword();
            Assert.IsType<ViewResult>(result);
        }

        // POST: /Profile/ChangePassword
        [Theory]
        [InlineData(null, "Login", "Login")]     // not logged in
        [InlineData(9999, null, null)]           // login not found
        public async Task ChangePassword_Post_InvalidUsers_ReturnsExpected(int? customerId, string expCtrl, string expAction)
        {
            // Arrange
            var controller = CreateControllerWithSession(customerId);
            // Act
            var result = await controller.ChangePassword("abc123", "newpass");
            // Assert
            if (expCtrl != null)
            {
                var redirect = Assert.IsType<RedirectToActionResult>(result);
                Assert.Equal(expAction, redirect.ActionName);
                Assert.Equal(expCtrl, redirect.ControllerName);
            }
            else
            {
                Assert.IsType<NotFoundResult>(result);
            }
        }

        [Fact]
        public async Task ChangePassword_Post_WrongOldPassword_AddsModelError()
        {
            // Arrange
            var controller = CreateControllerWithSession(2100);
            // Act
            var result = await controller.ChangePassword("wrongpass", "newpass");
            // Assert
            var view = Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey("OldPassword"));
        }

        [Fact]
        public async Task ChangePassword_Post_ValidPassword_UpdatesHashAndRedirects()
        {
            // Arrange
            var controller = CreateControllerWithSession(2100);

            // initialize TempData here too
            controller.TempData = new TempDataDictionary(controller.HttpContext, Mock.Of<ITempDataProvider>());
            // Act
            var result = await controller.ChangePassword("abc123", "xyz789");
            // Assert
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("Password changed successfully.", controller.TempData["Message"]);

            var login = await _context.Login.FirstAsync(l => l.CustomerID == 2100);
            Assert.True(_hasher.Verify("xyz789", login.PasswordHash));
        }

    }
}
