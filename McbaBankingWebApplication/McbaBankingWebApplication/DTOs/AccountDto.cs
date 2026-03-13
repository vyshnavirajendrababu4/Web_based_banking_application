//AccountDto
public record AccountDto(
    int AccountNumber,
    string AccountType, //Savings or Checking
    int CustomerID,
    List<TransactionDto> Transactions
);