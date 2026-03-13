//CustomerDto
public record CustomerDto(
    int CustomerID,
    string Name,
    string? Address,
    string? City,
    string? PostCode,
    List<AccountDto> Accounts,
    LoginDto Login
);