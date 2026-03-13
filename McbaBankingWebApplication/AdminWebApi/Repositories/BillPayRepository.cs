using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
//BillPayRepository
public class BillPayRepository : IBillPayRepository
{
    private readonly McbaBankingContext _db;
    public BillPayRepository(McbaBankingContext db) => _db = db;

    // Get the bill payment details
    public Task<List<BillPay>> GetBillDetailsAsync(int? customerId = null)
    {
        var q = _db.BillPay.Include(b => b.Account).AsQueryable();
        if (customerId.HasValue) q = q.Where(b => b.Account.CustomerID == customerId.Value);
        return q.OrderByDescending(b => b.BillPayID).ToListAsync();
    }

    //Set the bill payment status
    public async Task SetPaymentStatusAsync(int id, PaymentStatus status)
    {
        var b = await _db.BillPay.FindAsync(id);
        if (b is null) return;
        b.Status = status;
        await _db.SaveChangesAsync();
    }
}
