using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[Authorize]
[ApiController, Route("api/payees")]
public class PayeesController : ControllerBase
{
    private readonly IPayeeRepository _repo;
    public PayeesController(IPayeeRepository repo) => _repo = repo;

    //Get all payee details and filter the payee details by postcode
    [HttpGet]
    public async Task<IEnumerable<PayeeDto>> GetPayees([FromQuery] string? postcode)
    {
        var list = string.IsNullOrWhiteSpace(postcode)
            ? await _repo.GetAllPayeeDetailsAsync()
            : await _repo.FilterPayeeByPostcodeAsync(postcode);
        return list.Select(p => new PayeeDto(p.PayeeID, p.Name, p.Address, p.City, p.State, p.Postcode, p.Phone));
    }

    //Update payees details
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdatePayees(int id, PayeeDto dto)
    {
        var p = await _repo.GetPayeeDetailsByIdAsync(id);
        if (p is null) return NotFound();
        p.Name = dto.Name; p.Address = dto.Address; p.City = dto.City; p.State = dto.State; p.Postcode = dto.Postcode; p.Phone = dto.Phone;
        await _repo.UpdatePayeeDetailsAsync(p);
        return NoContent();
    }
}

//Payee DTO
public record PayeeDto(int PayeeID, string Name, string Address, string City, string State, string Postcode, string Phone);
