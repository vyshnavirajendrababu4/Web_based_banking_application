using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimpleHashing.Net;
using System.Text.RegularExpressions;

//ProfileController
namespace McbaBankingWebApplication.Controllers.Profile
{
    public class ProfileController : Controller
    {
        private readonly McbaBankingContext _context;
        private static readonly ISimpleHash s_simpleHash = new SimpleHash();

        // Constructor
        public ProfileController(McbaBankingContext context)
        {
            _context = context;
        }

        // GET: /Profile: Displays the profile details of the currently logged-in customer.
        public async Task<IActionResult> Index()
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            var customer = await _context.Customer
                .FirstOrDefaultAsync(c => c.CustomerID == customerId);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // GET: /Profile/Edit: Displays the profile edit form for the current customer.
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            var customer = await _context.Customer.FindAsync(customerId);
            if (customer == null)
                return NotFound();

            return View("EditProfile", customer);
        }

        // POST: /Profile/Edit: Handles profile update submissions, validates user input, and saves updated customer information to the database.
        // Displays validation errors if inputs are invalid.
        [HttpPost]
        public async Task<IActionResult> Edit(Customer updatedCustomer)
        {
            if (!ModelState.IsValid)
            {
                if (string.IsNullOrEmpty(updatedCustomer.Name))
                {
                    ModelState.AddModelError("Name", "Name is required!.");
                }
                else if (updatedCustomer.Name.Length > 50)
                {
                    ModelState.AddModelError("Name", "Name length should not be more than 50!");
                }
                if (!string.IsNullOrEmpty(updatedCustomer.TFN))
                {
                    // TFN format is XXX XXX XXX (exactly 9 digits, separated by the spaces)
                    var tfnPattern = @"^\d{3}\s\d{3}\s\d{3}$";
                    if (!Regex.IsMatch(updatedCustomer.TFN, tfnPattern))
                    {
                        ModelState.AddModelError("TFN", "TFN must be in the format: XXX XXX XXX.");
                    }
                }
                if (!string.IsNullOrEmpty(updatedCustomer.State))
                {
                    var statePattern = @"^[A-Za-z]{2,3}$";
                    if (!Regex.IsMatch(updatedCustomer.State, statePattern))
                    {
                        ModelState.AddModelError("State", "State must be a 2 or 3-letter Australian abbreviation (e.g., VIC, NSW).");
                    }
                }
                if (!string.IsNullOrEmpty(updatedCustomer.Postcode))
                {
                    var postcodePattern = @"^\d{4}$";
                    if (!Regex.IsMatch(updatedCustomer.Postcode, postcodePattern))
                    {
                        ModelState.AddModelError("Postcode", "Postcode must be exactly 4 digits.");
                    }
                }
                if (!string.IsNullOrEmpty(updatedCustomer.Mobile))
                {
                    var mobilePattern = @"^04\d{2}\s\d{3}\s\d{3}$";
                    if (!Regex.IsMatch(updatedCustomer.Mobile, mobilePattern))
                    {
                        ModelState.AddModelError("Mobile", "Mobile must be in the format: 04XX XXX XXX.");
                    }
                }
                return View("EditProfile", updatedCustomer);
            }
            var existingCustomer = await _context.Customer.FindAsync(updatedCustomer.CustomerID);
            if (existingCustomer == null)
                return NotFound();

            // Update editable fields
            existingCustomer.Name = updatedCustomer.Name;
            existingCustomer.TFN = updatedCustomer.TFN;
            existingCustomer.Address = updatedCustomer.Address;
            existingCustomer.City = updatedCustomer.City;
            existingCustomer.State = updatedCustomer.State;
            existingCustomer.Postcode = updatedCustomer.Postcode;
            existingCustomer.Mobile = updatedCustomer.Mobile;

            _context.Customer.Update(existingCustomer);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Profile updated successfully.";
            return RedirectToAction("Index");
        }

        // GET: /Profile/ChangePassword: Displays the password change form for the current customer.
        [HttpGet]
        public IActionResult ChangePassword() => View();

        // POST: /Profile/ChangePassword: Handles password change requests, verifies the current password, and updates the stored password hash.
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword)
        {
            var customerId = HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            if (customerId == null)
                return RedirectToAction("Login", "Login");

            var login = await _context.Login.FirstOrDefaultAsync(l => l.CustomerID == customerId);
            if (login == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(oldPassword))
            {
                ModelState.AddModelError("OldPassword", "Old Password is required.");
                return View();
            }
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("NewPassword", "New Password is required.");
                return View();
            }

            if (!s_simpleHash.Verify(oldPassword, login.PasswordHash))
            {
                ModelState.AddModelError("OldPassword", "Current password is incorrect.");
                return View();
            }
            if (s_simpleHash.Verify(newPassword, login.PasswordHash))
            {
                ModelState.AddModelError("PasswordUpdate", "New password should not be same as the Old password");
                return View();
            }

            // Hash and save new password
            login.PasswordHash = s_simpleHash.Compute(newPassword);
            _context.Login.Update(login);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Password changed successfully.";
            return RedirectToAction("Index");
        }
    }
}

