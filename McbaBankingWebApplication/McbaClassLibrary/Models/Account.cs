using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
public enum AccountType
{
    Checking = 'C',
    Saving = 'S'
}
public class Account
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Account number must be 4 digits.")]
    [Display(Name = "Account Number")]
    public int AccountNumber { get; set; }

    [Required, Display(Name = "Type")]
    [Column(TypeName = "char(1)")]
    [EnumDataType(typeof(AccountType), ErrorMessage = "Account Type must be C (Checking) or S (Saving).")]
    public AccountType AccountType { get; set; }

    [Required, ForeignKey("Customer")]
    public int CustomerID { get; set; }
    public virtual Customer Customer { get; set; }

    [Column(TypeName = "money")]
    [Required, DataType(DataType.Currency)]
    public decimal Balance { get; set; }

    [InverseProperty("Account")]
    public virtual List<Transaction> Transactions { get; set; }
    public virtual List<BillPay> BillPays { get; set; }

    [NotMapped]
    public decimal AvailableBalance
    {
        get
        {
            if (AccountType == AccountType.Saving) // Saving
                return Balance;
            else if (AccountType == AccountType.Checking) // Checking
                return Balance + 500;
            else
                return Balance;
        }
    }

}

