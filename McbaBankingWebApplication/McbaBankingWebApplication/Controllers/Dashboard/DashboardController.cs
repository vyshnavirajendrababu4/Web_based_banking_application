using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

//DashboardController
namespace McbaBankingWebApplication.Controllers.Dashboard
{
    public class DashboardController : Controller
    {
        private readonly McbaBankingContext _context;

        // constructor
        public DashboardController(McbaBankingContext context)
        {
            _context = context;
        }

        // Displays the dashboard view for the logged-in customer, showing all associated accounts.
        // Redirects to the login page if no valid session exists.
        // returns A view containing the customer's account list, or a redirect to the login page.</returns>
        public async Task<IActionResult> Index()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            var accounts = await _context.Account
                .Where(a => a.CustomerID == customerId)
                .ToListAsync();

            return View(accounts);
        }
    }
}
