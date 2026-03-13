using McbaBankingWebApplication.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace McbaBankingWebApplication.Controllers
{
    public class DepositController : Controller
    {
        private readonly McbaBankingContext _db;

        // Constructor
        public DepositController(McbaBankingContext db)
        {
            _db = db;
        }

        // GET: Deposit: Displays the deposit form with the customer’s available accounts, defaulting to the first account.
        // Redirects to login or dashboard if no valid session or accounts are found.
        // Returns The deposit view prepopulated with the customer’s account list.
        [HttpGet]
        public async Task<IActionResult> Deposit()
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            var myAccounts = await _db.Account
                .Where(a => a.CustomerID == customerId)
                .OrderBy(a => a.AccountNumber)
                .ToListAsync();

            if (myAccounts.Count == 0)
                return RedirectToAction("Dashboard", "Login");

            // First account pre-selected
            ViewBag.Accounts = new SelectList(myAccounts, "AccountNumber", "AccountNumber", myAccounts.First().AccountNumber);

            return View(new DepositViewModel
            {
                AccountNumber = myAccounts.First().AccountNumber
            });
        }

        // POST: Deposit: Handles the deposit submission, validates inputs, confirms the transaction, and updates account balance.
        // returns a confirmation view or redirect to the dashboard upon successful deposit
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Deposit(DepositViewModel vm, string? step)
        {
            // Step:1 Deposit view
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            // repopulating the dropdown
            var myAccounts = await _db.Account
                .Where(a => a.CustomerID == customerId)
                .OrderBy(a => a.AccountNumber)
                .ToListAsync();
            ViewBag.Accounts = new SelectList(myAccounts, "AccountNumber", "AccountNumber", vm.AccountNumber);

            // Validations
            if (vm.AccountNumber == 0)
                ModelState.AddModelError("AccountNumber", "Please select an account.");

            if (vm.Amount <= 0)
                ModelState.AddModelError("Amount", "Deposit amount must be greater than zero.");

            if (!ModelState.IsValid)
                return View(vm);

            // Step 2: confirm page
            if (string.Equals(step, "confirm", StringComparison.OrdinalIgnoreCase))
            {
                // Applying the deposit transaction
                var account = await _db.Account.FindAsync(vm.AccountNumber);
                if (account == null)
                {
                    ModelState.AddModelError("AccountNumber", "Account not found.");
                    return View(vm);
                }

                account.Balance += vm.Amount;

                var transaction = new Transaction
                {
                    AccountNumber = vm.AccountNumber,
                    TransactionType = TransactionType.Deposit,
                    Amount = vm.Amount,
                    Comment = vm.Comment,
                    TransactionTimeUtc = DateTime.UtcNow
                };

                _db.Transaction.Add(transaction);
                await _db.SaveChangesAsync();

                TempData["Message"] = $"Successfully deposited {vm.Amount:C} into account {vm.AccountNumber}.";
                return RedirectToAction("Dashboard", "Login");
            }

            // Otherwise shows confirmation screen
            return View("ConfirmDeposit", vm);
        }
    }
}
