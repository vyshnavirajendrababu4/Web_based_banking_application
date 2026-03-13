using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

//LoginRepository
public class LoginRepository : ILoginRepository
{
    private readonly McbaBankingContext _db;
    public LoginRepository(McbaBankingContext db) => _db = db;

    // Lock Login
    public async Task SetLockedLoginAsync(int customerId, bool locked)
    {
        var login = await _db.Login.FirstOrDefaultAsync(l => l.CustomerID == customerId);
        if (login is null) return;
        if (locked && !login.PasswordHash.StartsWith("LOCKED:"))
            login.PasswordHash = "LOCKED:" + login.PasswordHash;
        if (!locked && login.PasswordHash.StartsWith("LOCKED:"))
            login.PasswordHash = login.PasswordHash["LOCKED:".Length..];
        await _db.SaveChangesAsync();
    }
}

