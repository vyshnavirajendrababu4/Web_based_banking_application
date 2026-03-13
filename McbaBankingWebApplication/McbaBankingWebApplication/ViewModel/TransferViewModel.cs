using System.ComponentModel.DataAnnotations;

public class TransferViewModel
{
    [Required, Display(Name = "From Account")]
    public int FromAccountNumber { get; set; }

    [Required, Display(Name = "To Account")]
    public int ToAccountNumber { get; set; }

    [Required, Range(0.01, 1_000_000)]
    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }

    [StringLength(30)]
    public string? Comment { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (FromAccountNumber == ToAccountNumber)
            yield return new ValidationResult("From and To accounts cannot be the same.",
                new[] { nameof(ToAccountNumber) });
    }
}
