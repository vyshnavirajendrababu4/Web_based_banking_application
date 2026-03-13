using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
public class BillPaysController : Controller
{
    private readonly AdminApiClient _api;
    public BillPaysController(AdminApiClient api) => _api = api;

    public async Task<IActionResult> Index(int? customerId)
        => View(await _api.GetBillPaysAsync(customerId));

    //Block a Bill Pay
    [HttpPost] public async Task<IActionResult> Block(int id) { await _api.BlockBillAsync(id); return RedirectToAction(nameof(Index)); }
    
    //Unblock a Bill Pay
    [HttpPost] public async Task<IActionResult> Unblock(int id) { await _api.UnblockBillAsync(id); return RedirectToAction(nameof(Index)); }
}

