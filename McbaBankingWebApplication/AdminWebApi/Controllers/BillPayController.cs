using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
[ApiController, Route("api/billpays")]
public class BillPayController : ControllerBase
{
    private readonly IBillPayRepository _repo;
    public BillPayController(IBillPayRepository repo) => _repo = repo;

    //Get all the bill pay details
    [HttpGet]
    public async Task<IEnumerable<BillPayDto>> GetAllBillPayDetails([FromQuery] int? customerId)
    {
        var list = await _repo.GetBillDetailsAsync(customerId);
        return list.Select(b => new BillPayDto(
            b.BillPayID, b.AccountNumber, b.PayeeID, b.Amount, b.ScheduleTimeUtc,
            b.Period.ToString(), b.Status.ToString()));
    }

    //Block a bill payment
    [HttpPost("{id:int}/block")]
    public async Task<IActionResult> BlockBillPayment(int id)
    {
        await _repo.SetPaymentStatusAsync(id, PaymentStatus.Blocked);
        return NoContent();
    }

    //Unblock bill payment
    [HttpPost("{id:int}/unblock")]
    public async Task<IActionResult> UnblockBillPayment(int id)
    {
        await _repo.SetPaymentStatusAsync(id, PaymentStatus.Pending);
        return NoContent();
    }
}

public record BillPayDto(int BillPayID, int AccountNumber, int PayeeID, decimal Amount, DateTime ScheduleTimeUtc, string Period, string Status);
