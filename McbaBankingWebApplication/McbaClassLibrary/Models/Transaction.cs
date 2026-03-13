using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public enum TransactionType
{
    Deposit = 'D',        // Deposit
    Withdraw = 'W',       // Withdraw
    Transfer = 'T',       // Transfer
    ServiceCharge = 'S',  // Service Charge
    BillPay = 'B'         // BillPay
}
public class Transaction
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Required]
    public int TransactionID { get; set; }

    [Required]
    [Column(TypeName = "char(1)")]
    [EnumDataType(typeof(TransactionType), ErrorMessage = "Transaction Type must be one of: D (Deposit), W (Withdraw), T (Transfer), S (Service Charge), or B (BillPay).")]
    public TransactionType TransactionType { get; set; }

    [Required(ErrorMessage = "Account Number is required."), ForeignKey("Account")]
    public int AccountNumber { get; set; }
    public virtual Account Account { get; set; }

    [ForeignKey("DestinationAccount")]
    public int? DestinationAccountNumber { get; set; }
    public virtual Account? DestinationAccount { get; set; }

    [Required, Column(TypeName = "money")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be a positive value.")]
    public decimal Amount { get; set; }

    [StringLength(30, ErrorMessage = "Comment cannot exceed 30 characters.")]
    public string Comment { get; set; }

    [Required(ErrorMessage = "Transaction Time is required.")]
    public DateTime TransactionTimeUtc { get; set; }

    [NotMapped]
    public string DisplayTime =>
        TransactionTimeUtc.ToLocalTime().ToString("dd'/'MM'/'yyyy hh:mm tt", System.Globalization.CultureInfo.InvariantCulture);

    public override string ToString() =>
        $"{DisplayTime} | {TransactionType} | {Amount:C} | {Comment}";


}

