using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net;

public class Customer
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
    [Required, RegularExpression(@"^\d{4}$", ErrorMessage = "CustomerID must be 4 digits.")]
    public int CustomerID { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; }

    [StringLength(11)]
    [RegularExpression(@"^\d{3}\s\d{3}\s\d{3}$", ErrorMessage = "TFN must be of the format: XXX XXX XXX")]
    public string TFN { get; set; }

    [StringLength(50)]
    public string Address { get; set; }

    [StringLength(40)]
    public string City { get; set; }

    [StringLength(3)]
    [RegularExpression(@"^[A-Z]{2,3}$", ErrorMessage = "State must be 2 or 3 lettered Australian state.")]
    public string State { get; set; }

    [StringLength(4)]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Postcode must be exactly 4 digits.")]
    public string Postcode { get; set; }

    [StringLength(12)]
    [RegularExpression(@"^04\d{2}\s\d{3}\s\d{3}$", ErrorMessage = "Mobile must be of the format: 04XX XXX XXX")]
    public string Mobile { get; set; }

    public ICollection<Account> Accounts { get; set; } = new List<Account>();

}
