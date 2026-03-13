using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

//PayeeRepository
public class PayeeRepository : IPayeeRepository
{
    private readonly McbaBankingContext _db;
    public PayeeRepository(McbaBankingContext db) => _db = db;

    //Get All Payee Details
    public Task<List<Payee>> GetAllPayeeDetailsAsync() =>
        _db.Payee.OrderBy(p => p.Name).ToListAsync();

    //Filter Payee by post code
    public Task<List<Payee>> FilterPayeeByPostcodeAsync(string postcode) =>
        _db.Payee.Where(p => p.Postcode == postcode).OrderBy(p => p.Name).ToListAsync();

    //Get Payee Details By ID
    public Task<Payee?> GetPayeeDetailsByIdAsync(int id) => _db.Payee.FindAsync(id).AsTask();

    //Update payee details
    public async Task UpdatePayeeDetailsAsync(Payee p)
    {
        _db.Payee.Update(p);
        await _db.SaveChangesAsync();
    }
}
