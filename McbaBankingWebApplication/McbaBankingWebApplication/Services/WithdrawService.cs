using Microsoft.EntityFrameworkCore;

//WithdrawService
public class WithdrawService
{
    private readonly McbaBankingContext _db;
    private readonly ICurrentUser _user;
    private const decimal WithdrawFee = 0.01m;

    public WithdrawService(McbaBankingContext db, ICurrentUser user)
    {
        _db = db; _user = user;
    }

    // Count the transactions to find the chargable ones
    private async Task<int> CountCharagableTransactions(int accountNumber)
    {
        return await _db.Transaction
            .Where(t => t.AccountNumber == accountNumber &&
                        (t.TransactionType == TransactionType.Withdraw ||
                         t.TransactionType == TransactionType.Transfer))
            .CountAsync();
    }

    //Check if the transaction is free
    private async Task<bool> IsFreeTransactionAsync(int accountNumber)
    {
        var prior = await CountCharagableTransactions(accountNumber);
        return prior < 2;
    }

    //Withdraw functionality
    public async Task<(bool ok, string? error)> WithdrawFundsAync(int accountNumber, decimal amount, string? comment)
    {
        var me = _user.CustomerID;
        //Check if the customer is logged in
        if (me is null) return (false, "Not signed in.");

        var account = await _db.Account.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);

        //Check if the account is a valid one
        if (account is null) return (false, "Account not found.");
        if (account.CustomerID != me.Value) return (false, "You can only withdraw from your own accounts.");

        //Check if the amount is valid
        if (amount <= 0) return (false, "Amount must be greater than zero.");

        //Check the minimum balance
        decimal minAllowedBalance = account.AccountType switch
        {
            AccountType.Checking => -500m, // -500 for the Checking accounts
            AccountType.Saving => 0m,    // 0 for Savings account
            _ => 0m
        };

        var checkFreeOfCharge = await IsFreeTransactionAsync(accountNumber);
        var fee = checkFreeOfCharge ? 0m : WithdrawFee;
        var totalDebit = amount + fee;

        // Calculate the balance
        if (account.Balance - totalDebit < minAllowedBalance)
        {
            string rule = account.AccountType == AccountType.Checking
                ? "Checking account overdraft limit is -$500."
                : "Saving account cannot go below $0.";
            return (false, $"Insufficient funds. {rule}");
        }

        var nowUtc = DateTime.UtcNow;
        var note = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // Add the withdraw transaction
            _db.Transaction.Add(new Transaction
            {
                TransactionType = TransactionType.Withdraw,
                AccountNumber = accountNumber,
                DestinationAccountNumber = null,
                Amount = amount,
                Comment = note,
                TransactionTimeUtc = nowUtc
            });
            account.Balance -= amount;

            if (fee > 0)
            {
                //Add the service charge transaction
                _db.Transaction.Add(new Transaction
                {
                    TransactionType = TransactionType.ServiceCharge,
                    AccountNumber = accountNumber,
                    DestinationAccountNumber = null,
                    Amount = fee,
                    Comment = "ATM Withdraw Fee",
                    TransactionTimeUtc = nowUtc
                });
                account.Balance -= fee;
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"Withdraw failed: {ex.Message}");
        }
    }
}