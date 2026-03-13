using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

//StatementController
namespace McbaBankingWebApplication.Controllers.MyStatement
{
    public class StatementController : Controller
    {
        private readonly McbaBankingContext _context;
        private const int PageSize = 4;

        // constructor
        public StatementController(McbaBankingContext context)
        {
            _context = context;
        }

        // GET: /Statement: Displays a paginated statement view for the selected account.
        [HttpGet]
        public async Task<IActionResult> Index(int? accountNumber, int page = 1)
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            // Fetch accounts belonging to this customer
            var accounts = await _context.Account
                .Where(a => a.CustomerID == customerId)
                .ToListAsync();

            if (accounts.Count == 0)
                return RedirectToAction("Dashboard", "Login");

            ViewBag.Accounts = accounts;

            // If no account is selected yet, show the first
            var selectedAccount = accountNumber ?? accounts.First().AccountNumber;

            // Fetch account info
            var account = await _context.Account
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == selectedAccount && a.CustomerID == customerId);

            if (account == null)
                return RedirectToAction("Index");

            // Transactions ordered by time, newest first
            var transactions = account.Transactions
                .OrderByDescending(t => t.TransactionTimeUtc)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            var totalTransactions = account.Transactions.Count;
            var totalPages = (int)Math.Ceiling((double)totalTransactions / PageSize);

            ViewBag.SelectedAccount = account;
            ViewBag.Transactions = transactions;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View("Statement");
        }


        // Generates a printable version of the account statement, displaying all transactions for the selected account.
        [HttpGet]
        public async Task<IActionResult> Print(int accountNumber)
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            var account = await _context.Account
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == customerId);

            if (account == null)
                return RedirectToAction("Index");

            return View("PrintStatement", account);
        }
    }
}

