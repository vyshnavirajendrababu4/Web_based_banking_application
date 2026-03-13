using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

//TransferController
public class TransferController : Controller
{
    private readonly McbaBankingContext _db;
    private readonly TransferService _tx;
    private readonly ICurrentUser _user;

    public TransferController(McbaBankingContext db, TransferService tx, ICurrentUser user)
    {
        _db = db; _tx = tx; _user = user;
    }

    // Get the transaction details
    [HttpGet]
    public async Task<IActionResult> Transfer()
    {
        var me = _user.CustomerID;
        if (me is null) return RedirectToAction("Index", "Home");

        // Display the accounts of the logged in customer
        var sources = await _db.Account
            .Where(a => a.CustomerID == me.Value)
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();

        if (sources.Count == 0) return RedirectToAction("Dashboard", "Login");

        var destinations = await _db.Account
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();

        var vm = new TransferViewModel { FromAccountNumber = sources.First() };
        ViewBag.FromAccounts = new SelectList(sources, vm.FromAccountNumber);
        ViewBag.ToAccounts = new SelectList(destinations);
        return View(vm);
    }

    //Add a transaction details
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(TransferViewModel vm, string? step)
    {
        var me = _user.CustomerID;
        if (me is null) return RedirectToAction("Index", "Home");

        var sources = await _db.Account
            .Where(a => a.CustomerID == me.Value)
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();
        var destinations = await _db.Account
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();

        ViewBag.FromAccounts = new SelectList(sources, vm.FromAccountNumber);
        ViewBag.ToAccounts = new SelectList(destinations, vm.ToAccountNumber);

        if (!ModelState.IsValid) return View(vm);

        if (string.Equals(step, "confirm", StringComparison.OrdinalIgnoreCase))
        {
            var (ok, error) = await _tx.TransferFundsAsync(vm.FromAccountNumber, vm.ToAccountNumber, vm.Amount, vm.Comment);
            if (!ok) { ModelState.AddModelError("", error ?? "Transfer failed."); return View(vm); }

            return RedirectToAction("Dashboard", "Login");
        }

        return View("ConfirmTransfer", vm);
    }

    private async Task FillTransferSelectsAsync(int from, int to)
    {
        var nums = await _db.Account.OrderBy(a => a.AccountNumber)
                                     .Select(a => a.AccountNumber)
                                     .ToListAsync();
        ViewBag.FromAccounts = new SelectList(nums, from);
        ViewBag.ToAccounts = new SelectList(nums, to);
    }
}
