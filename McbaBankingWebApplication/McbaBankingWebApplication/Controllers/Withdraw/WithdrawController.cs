using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

//WithdrawController
public class WithdrawController : Controller
{
    private readonly McbaBankingContext _db;
    private readonly WithdrawService _tx;
    private readonly ICurrentUser _user;

    public WithdrawController(McbaBankingContext db, WithdrawService tx, ICurrentUser user)
    {
        _db = db; _tx = tx; _user = user;
    }

    // Get the Withdraw details
    [HttpGet]
    public async Task<IActionResult> Withdraw()
    {
        var me = _user.CustomerID;
        if (me is null) return RedirectToAction("Index", "Home");

        // Display only the logged in user details
        var myAccounts = await _db.Account
            .Where(a => a.CustomerID == me.Value)
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();

        if (myAccounts.Count == 0)
            return RedirectToAction("Dashboard", "Login");

        ViewBag.Accounts = new SelectList(myAccounts, myAccounts.First());
        return View(new WithdrawViewModel { AccountNumber = myAccounts.First() });
    }

    //Add a withdrawal
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(WithdrawViewModel vm, string? step)
    {
        var me = _user.CustomerID;
        if (me is null) return RedirectToAction("Index", "Home");

        // Display the accounts of the logged in user
        var myAccounts = await _db.Account
            .Where(a => a.CustomerID == me.Value)
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();
        ViewBag.Accounts = new SelectList(myAccounts, vm.AccountNumber);

        if (!ModelState.IsValid) return View(vm);

        if (string.Equals(step, "confirm", StringComparison.OrdinalIgnoreCase))
        {
            var (ok, error) = await _tx.WithdrawFundsAync(vm.AccountNumber, vm.Amount, vm.Comment);
            if (!ok) { ModelState.AddModelError("", error ?? "Withdraw failed."); return View(vm); }

            //Redirect to the Dashboard
            return RedirectToAction("Dashboard", "Login");
        }

        // shows confirmation
        return View("ConfirmWithdraw", vm);
    }

}
