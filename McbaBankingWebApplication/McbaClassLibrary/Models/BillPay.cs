using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public enum PaymentStatus { Pending = 0, Processing = 1, Succeeded = 2, Failed = 3, Paused = 4, Blocked = 5 }

public class BillPay
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Display(Name = "Bill pay ID")]
    public int BillPayID { get; set; }
    public int AccountNumber { get; set; }
    public virtual Account Account { get; set; }

    [Required(ErrorMessage = "Payee ID is required."), ForeignKey("Payee")]
    public int PayeeID { get; set; }
    public virtual Payee Payee { get; set; }

    [Column(TypeName = "money")]
    [Required(ErrorMessage = "Amount is required."), DataType(DataType.Currency)]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be positive.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "ScheduleTimeUtc is required.")]
    public DateTime ScheduleTimeUtc { get; set; }

    [Required(ErrorMessage = "Period is required.")]
    [Column(TypeName = "char(1)")]
    [EnumDataType(typeof(BillPayPeriod), ErrorMessage = "Period must be O (One-off) or M (Monthly).")]
    public BillPayPeriod Period { get; set; }

    [Required]
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
}

