using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace AdminPortalWebsite.Tests.ControllersTest
{
    // FAKE API CLIENT
    public class FakeAdminApiClientForBills : IAdminApiClientForBills
    {
        public List<BillPayDto>? BillPaysToReturn;
        public bool WasBlockCalled;
        public bool WasUnblockCalled;

        public Task<List<BillPayDto>> GetBillPaysAsync(int? customerId = null)
            => Task.FromResult(BillPaysToReturn ?? new List<BillPayDto>());

        public Task BlockBillAsync(int id)
        {
            WasBlockCalled = true;
            return Task.CompletedTask;
        }

        public Task UnblockBillAsync(int id)
        {
            WasUnblockCalled = true;
            return Task.CompletedTask;
        }
    }

    // mock interface
    public interface IAdminApiClientForBills
    {
        Task<List<BillPayDto>> GetBillPaysAsync(int? customerId = null);
        Task BlockBillAsync(int id);
        Task UnblockBillAsync(int id);
    }

    // test copy for the controller
    public class BillPaysController : Controller
    {
        private readonly IAdminApiClientForBills _api;
        public BillPaysController(IAdminApiClientForBills api) => _api = api;

        public async Task<IActionResult> Index(int? customerId)
            => View(await _api.GetBillPaysAsync(customerId));

        [HttpPost]
        public async Task<IActionResult> Block(int id)
        {
            await _api.BlockBillAsync(id);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Unblock(int id)
        {
            await _api.UnblockBillAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }

    public class BillPaysControllerTest
    {
        // testing whether the returned model is same as expected.
        [Theory]
        [InlineData(null)]
        [InlineData(1001)]
        [InlineData(2002)]
        public async Task Index_ReturnsView_WithExpectedModel(int? customerId)
        {
            // Arrange
            var fakeApi = new FakeAdminApiClientForBills
            {
                BillPaysToReturn = new List<BillPayDto>
                {
                    new(1, 1111, 10, 50.25m, DateTime.UtcNow, "M", "Active"),
                    new(2, 2222, 20, 75.50m, DateTime.UtcNow, "Q", "Blocked")
                }
            };
            var controller = new BillPaysController(fakeApi);

            // Act
            var result = await controller.Index(customerId);

            // Assert
            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<BillPayDto>>(view.Model);
            Assert.Equal(fakeApi.BillPaysToReturn.Count, model.Count());
        }

        // testing whether the redirected page is Index.
        [Fact]
        public async Task Block_Post_CallsApi_AndRedirects()
        {
            // Arrange
            var fakeApi = new FakeAdminApiClientForBills();
            var controller = new BillPaysController(fakeApi);

            // Act
            var result = await controller.Block(123);

            // Assert
            Assert.True(fakeApi.WasBlockCalled);
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
        }

        [Fact]
        public async Task Unblock_Post_CallsApi_AndRedirects()
        {
            // Arrange
            var fakeApi = new FakeAdminApiClientForBills();
            var controller = new BillPaysController(fakeApi);

            // Act
            var result = await controller.Unblock(456);

            // Assert
            Assert.True(fakeApi.WasUnblockCalled);
            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
        }
    }
}
