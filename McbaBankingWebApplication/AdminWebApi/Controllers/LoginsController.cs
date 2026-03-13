using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[Authorize]
[ApiController, Route("api/logins")]
public class LoginsController : ControllerBase
{
    private readonly ILoginRepository _repo;
    public LoginsController(ILoginRepository repo) => _repo = repo;

    //Lock customer's login
    [HttpPost("{customerId:int}/lock")]
    public async Task<IActionResult> LockCustomerLogin(int customerId)
    {
        await _repo.SetLockedLoginAsync(customerId, true);
        return NoContent();
    }

    //Unlock customer login
    [HttpPost("{customerId:int}/unlock")]
    public async Task<IActionResult> UnlockCustomerLogin(int customerId)
    {
        await _repo.SetLockedLoginAsync(customerId, false);
        return NoContent();
    }
}
