using System.ComponentModel.DataAnnotations;

public class WithdrawViewModel
{
    [Required]
    [Display(Name = "From Account")]
    public int AccountNumber { get; set; }

    [Required, Range(0.01, 1_000_000)]
    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }

    [StringLength(30)]
    public string? Comment { get; set; }
}
