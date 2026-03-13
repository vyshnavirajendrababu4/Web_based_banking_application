using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimpleHashing.Net;
using System.Runtime.Intrinsics.X86;

//LoginController
namespace McbaBankingWebApplication.Controllers
{
    public class LoginController : Controller
    {
        private static readonly ISimpleHash s_simpleHash = new SimpleHash();
        private readonly McbaBankingContext _context;

        // Constructor
        public LoginController(McbaBankingContext context)
        {
            _context = context;
        }

        // Get Login: Displays the login view for user authentication.
        public IActionResult Login() => View();

        // Handles user login validation by verifying credentials against stored password hashes.
        // sets session variables for authenticated users and redirects to the dashboard upon success.
        [HttpPost]
        public async Task<IActionResult> Index(string loginID, string password)
        {
            var login = await _context.Login
                .Include(l => l.Customer)
                .FirstOrDefaultAsync(l => l.LoginID == loginID);

            if (login == null || string.IsNullOrEmpty(password) ||
                !s_simpleHash.Verify(password, login.PasswordHash))
            {
                if (string.IsNullOrEmpty(loginID))
                {
                    ModelState.AddModelError("LoginID", "Login ID is required!.");
                }
                else if (loginID.Length != 8)
                {
                    ModelState.AddModelError("LoginID", "Login ID must be exactly 8 characters long!");
                }

                if (string.IsNullOrEmpty(password))
                {
                    ModelState.AddModelError("password", "Password is required!.");
                }
                ModelState.AddModelError("LoginFailed", "Invalid Login ID or Password.");
                return View("Login", new Login { LoginID = loginID });
            }

            // Save the session details
            HttpContext.Session.SetInt32(nameof(Customer.CustomerID), login.CustomerID);
            HttpContext.Session.SetString(nameof(Customer.Name), login.Customer?.Name ?? "");

            return RedirectToAction("Dashboard");
        }

        // Displays the customer dashboard after successful login.
        public async Task<IActionResult> Dashboard()
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Index");

            var customer = await _context.Customer
                .Include(c => c.Accounts)
                .FirstOrDefaultAsync(c => c.CustomerID == customerId);

            if (customer == null)
                return RedirectToAction("Index");

            return View(customer);
        }

        // Logs the user out by clearing all session data and redirecting to the login page.
        [HttpGet]
        public IActionResult Logout()
        {
            // Clear the session details
            HttpContext.Session.Clear();

            // Redirect to the login page
            return RedirectToAction("Login", "Login");
        }
    }
}
