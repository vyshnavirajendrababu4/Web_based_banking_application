using System.ComponentModel.DataAnnotations;

public class BillPayCreateViewModel
{
    [Required] public int AccountNumber { get; set; }
    [Required] public int PayeeID { get; set; }

    [Required, Range(0.01, 1_000_000)]
    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }

    [Required, Display(Name = "First run (local)")]
    public DateTime FirstRunLocal { get; set; }

    [Required]
    public BillPayPeriod Period { get; set; }
}
