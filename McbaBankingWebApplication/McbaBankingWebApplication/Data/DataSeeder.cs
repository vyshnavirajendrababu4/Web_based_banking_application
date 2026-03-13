using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

//DataSeeder
public class DataSeeder
{
    private readonly McbaBankingContext _db;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;

    public DataSeeder(McbaBankingContext db, IHttpClientFactory httpFactory, IConfiguration config)
    {
        _db = db;
        _httpFactory = httpFactory;
        _config = config;
    }

    public async Task InitializeAsync(IServiceProvider _)
    {
        // Seed only if customers doesn't exists
        if (await _db.Customer.AnyAsync()) return;

        var url = _config["SeedApi:BaseUrl"]
                  ?? throw new InvalidOperationException("SeedApi:CustomersUrl missing");

        var client = _httpFactory.CreateClient();
        var json = await client.GetStringAsync(url);

        //Deserialize the objects
        var customers = JsonConvert.DeserializeObject<List<CustomerDto>>(
            json,
            new JsonSerializerSettings { DateFormatString = "dd/MM/yyyy hh:mm:ss tt" }
        ) ?? new List<CustomerDto>();

        // Map the data into entities
        var au = new CultureInfo("en-AU");
        foreach (var c in customers)
        {
            _db.Customer.Add(new Customer
            {
                CustomerID = c.CustomerID,
                Name = c.Name,
                Address = c.Address,
                City = c.City,
                Postcode = c.PostCode
            });

            _db.Login.Add(new Login
            {
                LoginID = c.Login.LoginID,
                CustomerID = c.CustomerID,
                PasswordHash = c.Login.PasswordHash
            });

            foreach (var a in c.Accounts)
            {
                var acctType = a.AccountType?.Trim().ToUpperInvariant() switch
                {
                    "C" => AccountType.Checking,
                    "S" => AccountType.Saving,
                    _ => AccountType.Checking
                };

                var account = new Account
                {
                    AccountNumber = a.AccountNumber,
                    CustomerID = a.CustomerID,
                    AccountType = acctType,
                    Balance = 0m
                };
                _db.Account.Add(account);

                decimal running = 0m;
                foreach (var t in a.Transactions)
                {
                    // Store as UTC time
                    var when = DateTime.ParseExact(t.TransactionTimeUtc,
                                                   "dd/MM/yyyy hh:mm:ss tt",
                                                   au,
                                                   DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

                    _db.Transaction.Add(new Transaction
                    {
                        TransactionType = TransactionType.Deposit,
                        AccountNumber = a.AccountNumber,
                        DestinationAccountNumber = null,
                        Amount = t.Amount,
                        Comment = t.Comment,
                        TransactionTimeUtc = when
                    });

                    running += t.Amount;
                }

                account.Balance = running;
            }
        }

        await _db.SaveChangesAsync();
    }
}