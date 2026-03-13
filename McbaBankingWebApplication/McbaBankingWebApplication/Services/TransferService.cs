using Microsoft.EntityFrameworkCore;

//TransferService
public class TransferService
{
    private readonly McbaBankingContext _db;
    private readonly ICurrentUser _user;
    //Transfer Fee
    private const decimal TransferFee = 0.05m;
    public TransferService(McbaBankingContext db, ICurrentUser user)
    {
        _db = db; _user = user;
    }

    //Get the count of transactions to see if it's chargable for a service fee
    private async Task<int> CalculateChargableTransactions(int accountNumber)
    {
        return await _db.Transaction
            .Where(t => t.AccountNumber == accountNumber &&
                        (t.TransactionType == TransactionType.Withdraw ||
                         t.TransactionType == TransactionType.Transfer))
            .CountAsync();
    }

    //Check if the transaction is free
    private async Task<bool> CheckFreeTransaction(int accountNumber)
        => (await CalculateChargableTransactions(accountNumber)) < 2;

    // Calculate the account minimum balance
    private static decimal MinAllowedBalance(AccountType type) => type switch
    {
        AccountType.Checking => -500m, // C
        AccountType.Saving => 0m,    // S
        _ => 0m
    };

    public async Task<(bool ok, string? error)> TransferFundsAsync(
        int fromAccountNumber, int toAccountNumber, decimal amount, string? comment)
    {
        var me = _user.CustomerID;
        //Check if the customer logged in
        if (me is null) return (false, "Not signed in.");

        //Check the source account
        var sourceAccount = await _db.Account.FirstOrDefaultAsync(a => a.AccountNumber == fromAccountNumber);
        if (sourceAccount is null) return (false, "Source account not found.");
        if (sourceAccount.CustomerID != me.Value) return (false, "You can only transfer from your own accounts.");

        //Check the destination account
        var destinationAccount = await _db.Account.FirstOrDefaultAsync(a => a.AccountNumber == toAccountNumber);
        if (destinationAccount is null) return (false, "Destination account not found.");

        //Check the amount is a valid amount
        if (amount <= 0) return (false, "Amount must be greater than zero.");
        if (fromAccountNumber == toAccountNumber) return (false, "From and To accounts cannot be the same.");

        // Calculate the fee
        var isFree = await CheckFreeTransaction(fromAccountNumber);
        var fee = isFree ? 0m : TransferFee;
        var totalDebit = amount + fee;

        // ✅ Enforce account-type min balance on the **source** account
        var minBalance = MinAllowedBalance(sourceAccount.AccountType);
        if (sourceAccount.Balance - totalDebit < minBalance)
        {
            var rule = sourceAccount.AccountType == AccountType.Checking
                ? "Checking account overdraft limit is -$500."
                : "Saving account cannot go below $0.";
            return (false, $"Insufficient funds. {rule}");
        }

        var nowUtc = DateTime.UtcNow;
        var note = string.IsNullOrWhiteSpace(comment) ? null : comment?.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // Add the source transaction
            _db.Transaction.Add(new Transaction
            {
                TransactionType = TransactionType.Transfer,
                AccountNumber = fromAccountNumber,
                DestinationAccountNumber = toAccountNumber,
                Amount = amount,
                Comment = note,
                TransactionTimeUtc = nowUtc
            });

            // Add the destination transaction
            _db.Transaction.Add(new Transaction
            {
                TransactionType = TransactionType.Transfer,
                AccountNumber = toAccountNumber,
                DestinationAccountNumber = null,
                Amount = amount,
                Comment = string.IsNullOrWhiteSpace(note) ? "Transfer received" : note,
                TransactionTimeUtc = nowUtc
            });

            sourceAccount.Balance -= amount;
            destinationAccount.Balance += amount;

            // Service charge (if applicable) on source
            if (fee > 0)
            {
                _db.Transaction.Add(new Transaction
                {
                    TransactionType = TransactionType.ServiceCharge,
                    AccountNumber = fromAccountNumber,
                    Amount = fee,
                    Comment = "Account Transfer Fee",
                    TransactionTimeUtc = nowUtc
                });
                sourceAccount.Balance -= fee;
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"Transfer failed: {ex.Message}");
        }
    }

    //Bill pay functionality
    public async Task<(bool ok, string? error)> BillPayAsync(int accountNumber, decimal amount, string comment)
    {
        //Check if the amount is a valid amount
        if (amount <= 0) return (false, "Amount must be greater than zero.");

        //Check if the account is valid
        var account = await _db.Account.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);
        if (account is null) return (false, "Account not found.");

        var minBalance = MinAllowedBalance(account.AccountType);
        if (account.Balance - amount < minBalance)
        {
            var rule = account.AccountType == AccountType.Checking
                ? "Checking account overdraft limit is -$500."
                : "Saving account cannot go below $0.";
            return (false, $"Insufficient funds. {rule}");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            //Add the Bill pay transaction
            _db.Transaction.Add(new Transaction
            {
                TransactionType = TransactionType.BillPay,
                AccountNumber = accountNumber,
                DestinationAccountNumber = null,
                Amount = amount,
                Comment = comment,
                TransactionTimeUtc = DateTime.UtcNow
            });

            account.Balance -= amount;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"BillPay debit failed: {ex.Message}");
        }
    }
}