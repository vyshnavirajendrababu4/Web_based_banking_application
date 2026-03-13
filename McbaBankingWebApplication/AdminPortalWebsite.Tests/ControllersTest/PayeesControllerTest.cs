using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using System.Net.Http;
using Microsoft.Extensions.Configuration;

namespace AdminPortalWebsite.Tests.ControllersTest
{
    public interface IAdminApiClient
    {
        Task<List<PayeeDto>> GetPayeesAsync(string? postcode = null);
        Task UpdatePayeeAsync(int id, PayeeDto dto);
    }

    public class FakeAdminApiClient : IAdminApiClient
    {
        public List<PayeeDto>? PayeesToReturn;
        public bool WasUpdateCalled;

        public Task<List<PayeeDto>> GetPayeesAsync(string? postcode = null)
            => Task.FromResult(PayeesToReturn ?? new List<PayeeDto>());

        public Task UpdatePayeeAsync(int id, PayeeDto dto)
        {
            WasUpdateCalled = true;
            return Task.CompletedTask;
        }
    }

    public class PayeesController : Controller
    {
        private readonly IAdminApiClient _api;
        public PayeesController(IAdminApiClient api) => _api = api;

        public async Task<IActionResult> Index(string? postcode)
        {
            var list = await _api.GetPayeesAsync(postcode);
            ViewBag.Postcode = postcode;
            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var payees = await _api.GetPayeesAsync();
            var p = payees.FirstOrDefault(x => x.PayeeID == id);
            return p is null ? NotFound() : View(p);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PayeeDto dto)
        {
            await _api.UpdatePayeeAsync(id, dto);
            return RedirectToAction(nameof(Index));
        }
    }

    public class PayeesControllerTest
    {
        [Theory]
        [InlineData(null)]
        [InlineData("2000")]
        [InlineData("3000")]
        public async Task Index_ReturnsView_WithExpectedModel(string? postcode)
        {
            // Arrange
            var fakeApi = new FakeAdminApiClient
            {
                PayeesToReturn = new List<PayeeDto>
                {
                    new(1, "John Doe", "123 Main", "Sydney", "NSW", "2000", "1234"),
                    new(2, "Jane Smith", "456 Queen", "Melbourne", "VIC", "3000", "5678")
                }
            };
            var controller = new PayeesController(fakeApi);

            // Act
            var result = await controller.Index(postcode);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<PayeeDto>>(view.Model);
            Assert.Equal(fakeApi.PayeesToReturn.Count, model.Count());
            Assert.Equal(postcode, controller.ViewBag.Postcode);
        }

        [Fact]
        public async Task Edit_Get_ReturnsView_WhenPayeeFound()
        {
            // Arrange
            var fakeApi = new FakeAdminApiClient
            {
                PayeesToReturn = new List<PayeeDto>
                {
                    new(1, "Alice", "1 Street", "City", "ST", "3000", "0000")
                }
            };
            var controller = new PayeesController(fakeApi);

            // Act
            var result = await controller.Edit(1);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            var payee = Assert.IsType<PayeeDto>(view.Model);
            Assert.Equal(1, payee.PayeeID);
        }

        [Fact]
        public async Task Edit_Get_ReturnsNotFound_WhenPayeeMissing()
        {
            // Arrange
            var fakeApi = new FakeAdminApiClient
            {
                PayeesToReturn = new List<PayeeDto>() // empty
            };
            var controller = new PayeesController(fakeApi);

            // Act
            var result = await controller.Edit(99);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_Post_CallsApi_AndRedirects()
        {
            // Arrange
            var fakeApi = new FakeAdminApiClient();
            var controller = new PayeesController(fakeApi);

            var dto = new PayeeDto(1, "Updated", "New St", "City", "ST", "3000", "9999");
            // Act
            var result = await controller.Edit(1, dto);
            // Assert
            Assert.True(fakeApi.WasUpdateCalled);
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
        }
    }
}
