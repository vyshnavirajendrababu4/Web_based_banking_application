using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

//BillPayController
public class BillPayController : Controller
{
    private readonly McbaBankingContext _db;
    private readonly ICurrentUser _user;
    private readonly TransferService _tx;

    public BillPayController(McbaBankingContext db, ICurrentUser user, TransferService tx)
    {
        _db = db; _user = user; _tx = tx;
    }

    [HttpGet]
    public async Task<IActionResult> BillPay()
    {
        var me = _user.CustomerID;
        //Redirect back to Home page if the customer is null
        if (me is null) return RedirectToAction("Index", "Home");

        //Display the Bill payments
        var items = await _db.BillPay
            .Include(b => b.Payee)
            .Include(b => b.Account)
            .Where(b => b.Account.CustomerID == me.Value)
            .OrderByDescending(b => b.BillPayID)
            .AsNoTracking()
            .ToListAsync();

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> AddBillPay()
    {
        //Get all the Bill pay details
        var me = _user.CustomerID;
        if (me is null) return RedirectToAction("Index", "Home");

        var myAccounts = await _db.Account
            .Where(a => a.CustomerID == me.Value)
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();

        ViewBag.Accounts = new SelectList(myAccounts);
        ViewBag.Payees = new SelectList(await _db.Payee.OrderBy(p => p.Name).ToListAsync(), "PayeeID", "Name");

        return View(new BillPayCreateViewModel
        {
            FirstRunLocal = DateTime.Now,
            Period = BillPayPeriod.OneOff
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBillPay(BillPayCreateViewModel vm)
    {
        var me = _user.CustomerID;
        if (me is null) return RedirectToAction("Index", "Home");

        // Get the account numbers for the drop down
        var myAccounts = await _db.Account
            .Where(a => a.CustomerID == me.Value)
            .OrderBy(a => a.AccountNumber)
            .Select(a => a.AccountNumber)
            .ToListAsync();
        ViewBag.Accounts = new SelectList(myAccounts, vm.AccountNumber);
        ViewBag.Payees = new SelectList(await _db.Payee.OrderBy(p => p.Name).ToListAsync(), "PayeeID", "Name", vm.PayeeID);

        if (!ModelState.IsValid) return View(vm);

        // Display only the accounts of the logged in customer
        var account = await _db.Account.FirstOrDefaultAsync(a => a.AccountNumber == vm.AccountNumber && a.CustomerID == me.Value);
        if (account is null)
        {
            ModelState.AddModelError("", "Bill payments can be scheduled for your own accounts only");
            return View(vm);
        }
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");
        var firstUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(vm.FirstRunLocal, DateTimeKind.Unspecified), tz);
        var nowUtc = DateTime.UtcNow;
        if (vm.FirstRunLocal < nowUtc.AddSeconds(-5))
        {
            ModelState.AddModelError(nameof(vm.FirstRunLocal), "Schedule time cannot be in the past.");
            return View(vm);
        }
        decimal minAllowed = account.AccountType switch
        {
            AccountType.Checking => -500m, // Checking account balance can go upto -500
            AccountType.Saving => 0m,
            _ => 0m
        };

        var balanceAllowed = account.Balance - vm.Amount;

        if (balanceAllowed < minAllowed)
        {
            var rule = account.AccountType == AccountType.Checking
                ? "Checking account overdraft limit is -$500."
                : "Saving account cannot go below $0.";
            ModelState.AddModelError(string.Empty, $"Insufficient funds. {rule}");
            return View(vm);
        }

        var bill = new BillPay
        {
            AccountNumber = vm.AccountNumber,
            PayeeID = vm.PayeeID,
            Amount = vm.Amount,
            ScheduleTimeUtc = firstUtc,
            Period = vm.Period,
            Status = PaymentStatus.Pending
        };
        //Add the Bill into the DB
        _db.BillPay.Add(bill);
        await _db.SaveChangesAsync();

        //Get the future OneOff payments
        if (vm.Period == BillPayPeriod.OneOff && firstUtc <= DateTime.UtcNow)
        {
            var (ok, err) = await _tx.BillPayAsync(bill.AccountNumber, bill.Amount, $"BillPay to Payee:{bill.PayeeID}");
            if (!ok)
            {
                bill.Status = PaymentStatus.Failed;
                //Retry after 1hr for a failed payments
                bill.ScheduleTimeUtc = DateTime.UtcNow.AddHours(1);
                await _db.SaveChangesAsync();
                ModelState.AddModelError("", err ?? "Bill pay failed.");
                return View(vm);
            }
            //Add the bill payments to the system
            bill.Status = PaymentStatus.Succeeded;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction("BillPay", "BillPay");
    }

    //Pause the ongoing payments
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Pause(int id)
    {
        var bill = await _db.BillPay.FindAsync(id);
        if (bill is null) return NotFound();

        if (bill.Status == PaymentStatus.Blocked)
        {
            TempData["Error"] = "Blocked by Admin, Please contact the Admin";
            return RedirectToAction(nameof(Index));
        }

        if (bill.Status != PaymentStatus.Pending)
        {
            TempData["Error"] = "Only pending bills can be paused.";
            return RedirectToAction(nameof(Index));
        }

        //Set the payment status to paused
        bill.Status = PaymentStatus.Paused;
        await _db.SaveChangesAsync();
        TempData["Status"] = "Bill paused.";
        return RedirectToAction("BillPay", "BillPay");
    }

    //Resume the payments
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resume(int id)
    {
        var me = _user.CustomerID;
        var bill = await _db.BillPay.Include(b => b.Account)
            .FirstOrDefaultAsync(b => b.BillPayID == id && b.Account.CustomerID == me);
        if (bill == null) return NotFound();

        //Set the bill payment status to pending
        bill.Status = PaymentStatus.Pending;
        await _db.SaveChangesAsync();
        return RedirectToAction("BillPay", "BillPay");
    }

    //Retry the Bill pay
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retry(int id)
    {
        var me = _user.CustomerID;
        var bill = await _db.BillPay.Include(b => b.Account)
            .FirstOrDefaultAsync(b => b.BillPayID == id && b.Account.CustomerID == me);
        if (bill is null) return NotFound();

        bill.Status = PaymentStatus.Pending;
        bill.ScheduleTimeUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return RedirectToAction("BillPay", "BillPay");
    }

    //Cancel the Bill payments
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var me = _user.CustomerID;
        var bill = await _db.BillPay.Include(b => b.Account)
            .FirstOrDefaultAsync(b => b.BillPayID == id && b.Account.CustomerID == me);
        if (bill is null) return NotFound();

        _db.BillPay.Remove(bill);
        await _db.SaveChangesAsync();
        return RedirectToAction("BillPay", "BillPay");
    }

}