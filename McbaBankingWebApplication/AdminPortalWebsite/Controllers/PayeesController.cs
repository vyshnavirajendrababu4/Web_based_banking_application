using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

[Authorize]
public class PayeesController : Controller
{
    private readonly AdminApiClient _api;
    public PayeesController(AdminApiClient api) => _api = api;

    public async Task<IActionResult> Index(string? postcode)
    {
        var list = await _api.GetPayeesAsync(postcode);
        ViewBag.Postcode = postcode;
        return View(list);
    }

    //Get the Payee details

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = (await _api.GetPayeesAsync()).First(x => x.PayeeID == id);
        return View(new PayeeEditViewModel
        {
            PayeeID = p.PayeeID,
            Name = p.Name,
            Address = p.Address,
            City = p.City,
            State = p.State,
            Postcode = p.Postcode,
            Phone = p.Phone
        });
    }

    //Edit the Payee Details
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PayeeEditViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        try
        {
            await _api.UpdatePayeeAsync(vm.PayeeID,
                new PayeeDto(vm.PayeeID, vm.Name, vm.Address, vm.City, vm.State, vm.Postcode, vm.Phone));
            TempData["Status"] = "Payee updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            if (ex.Data["ResponseBody"] is string body && !string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("errors", out var errors))
                    {
                        foreach (var prop in errors.EnumerateObject())
                        {
                            var key = prop.Name;
                            foreach (var msg in prop.Value.EnumerateArray())
                                ModelState.AddModelError(key, msg.GetString());
                        }
                    }
                    else if (doc.RootElement.TryGetProperty("detail", out var detail))
                    {
                        ModelState.AddModelError(string.Empty, detail.GetString() ?? "Validation failed.");
                    }
                }
                catch { ModelState.AddModelError(string.Empty, "Validation failed."); }
            }
            else
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            return View(vm);
        }
    }
}