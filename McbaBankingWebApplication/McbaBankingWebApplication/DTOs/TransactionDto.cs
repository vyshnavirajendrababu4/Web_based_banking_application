//TransactionDto
public record TransactionDto(
    decimal Amount,
    string? Comment,
    string TransactionTimeUtc
);