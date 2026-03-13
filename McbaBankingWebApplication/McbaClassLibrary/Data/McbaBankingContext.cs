using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

//McbaBankingContext
public class McbaBankingContext : DbContext
{
    public McbaBankingContext(DbContextOptions<McbaBankingContext> options) : base(options)
    { }

    public DbSet<Customer> Customer { get; set; }
    public DbSet<Login> Login { get; set; }
    public DbSet<Account> Account { get; set; }
    public DbSet<Transaction> Transaction { get; set; }
    public DbSet<BillPay> BillPay { get; set; }
    public DbSet<Payee> Payee { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        //Login
        builder.Entity<Login>().ToTable(b =>
        {
            b.HasCheckConstraint("CH_Login_LoginID", "len(LoginID) = 8");
            b.HasCheckConstraint("CH_Login_PasswordHash", "len(PasswordHash) = 94");
        });

        //Account
        builder.Entity<Account>(b =>
        {
            //Storing Account Type as Enum
            b.Property(x => x.AccountType)
                .HasConversion(v => (char)v, v => (AccountType)v)
                .HasColumnType("char(1)")
                .IsRequired();

            b.ToTable(t =>
            {
                //Account constraints
                t.HasCheckConstraint(
                    "CH_Account_Balance",
                    $"(AccountType = '{(char)AccountType.Saving}' AND Balance >= 0) OR " +
                    $"(AccountType = '{(char)AccountType.Checking}' AND Balance >= -500)"
                );

                var validValues = string.Join(',',
                    Enum.GetValues<AccountType>()
                    .Cast<AccountType>()
                    .Select(v => $"'{(char)v}'"));
                t.HasCheckConstraint("CH_Account_AccountType", $"AccountType in ({validValues})");
            });
        });

        //Transaction
        builder.Entity<Transaction>(b =>
        {
            b.Property(x => x.TransactionType)
                .HasConversion(v => (char)v, v => (TransactionType)v)
                .HasColumnType("char(1)")
                .IsRequired();

            b.ToTable(t =>
            {
                // Check contraint to see if transaction amount is greater than zero
                t.HasCheckConstraint("CH_Transaction_Amount", "Amount > 0");

                var validValues = string.Join(',',
                    Enum.GetValues<TransactionType>()
                    .Cast<TransactionType>()
                    .Select(v => $"'{(char)v}'"));
                t.HasCheckConstraint("CH_Transaction_TransactionType", $"TransactionType in ({validValues})");
            });
        });

        //Bill Pay
        builder.Entity<Payee>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(50).IsRequired();
            e.Property(p => p.Address).HasMaxLength(50).IsRequired();
            e.Property(p => p.City).HasMaxLength(40).IsRequired();
            e.Property(p => p.State).HasMaxLength(3).IsRequired().IsUnicode(false);
            e.Property(p => p.Postcode).HasMaxLength(4).IsRequired().IsUnicode(false);
            e.Property(p => p.Phone).HasMaxLength(14).IsRequired().IsUnicode(false);

            // Hard coded the Payee Details
            e.HasData(
                new Payee
                {
                    PayeeID = 1,
                    Name = "Telstra",
                    Address = "242 Exhibition St",
                    City = "Melbourne",
                    State = "VIC",
                    Postcode = "3000",
                    Phone = "(03) 8647 0000"
                },
                new Payee
                {
                    PayeeID = 2,
                    Name = "Optus",
                    Address = "1 Lyonpark Rd",
                    City = "Macquarie Park",
                    State = "NSW",
                    Postcode = "2113",
                    Phone = "(02) 8082 6800"
                },
                new Payee
                {
                    PayeeID = 3,
                    Name = "Vodafone",
                    Address = "177 Pacific Hwy",
                    City = "North Sydney",
                    State = "NSW",
                    Postcode = "2060",
                    Phone = "(02) 8073 4500"
                }
            );
        });
        var periodConverter = new ValueConverter<BillPayPeriod, string>(
        toDb => ((char)toDb).ToString(),
        fromDb => (BillPayPeriod)fromDb[0]);

        builder.Entity<BillPay>(e =>
        {
            e.Property(b => b.Period)
             .HasConversion(periodConverter)
             .HasColumnType("char(1)");

            e.HasOne(b => b.Account)
             .WithMany(a => a.BillPays)
             .HasForeignKey(b => b.AccountNumber)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(b => b.Payee)
             .WithMany()
             .HasForeignKey(b => b.PayeeID)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Transaction>()
            .HasOne(x => x.Account)
            .WithMany(x => x.Transactions)
            .HasForeignKey(x => x.AccountNumber);

        builder.Entity<Transaction>()
            .HasOne(x => x.DestinationAccount)
            .WithMany()
            .HasForeignKey(x => x.DestinationAccountNumber)
            .OnDelete(DeleteBehavior.Restrict);
    }

}
