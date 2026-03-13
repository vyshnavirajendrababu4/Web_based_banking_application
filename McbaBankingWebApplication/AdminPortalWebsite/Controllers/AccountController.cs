using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

//AccounntController
public class AccountController : Controller
{
    private readonly IConfiguration _cfg;

    public AccountController(IConfiguration cfg) => _cfg = cfg;

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(vm);

        // Check if the admin credentails are valid
        var validUsername = string.Equals(vm.Username, "admin", StringComparison.OrdinalIgnoreCase);
        var validPassword = vm.Password == "admin";
        if (!validUsername || !validPassword)
        {
            // Display if the login credentails are invalid
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(vm);
        }

        // Cookie sign in
        var claims = new List<Claim> { new Claim(ClaimTypes.Name, vm.Username) };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        try
        {
        }
        catch (Exception ex)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Error"] = $"Admin API authentication failed: {ex.Message}";
            return View(vm);
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}

public class LoginViewModel
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Username is required.")]
    public string Username { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Password is required.")]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string Password { get; set; } = "";
}
