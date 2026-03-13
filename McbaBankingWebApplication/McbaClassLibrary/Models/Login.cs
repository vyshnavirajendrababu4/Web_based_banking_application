using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
public class Login
{
    [Key, Required(ErrorMessage ="Login ID is required"), Column(TypeName = "char(8)")]
    [RegularExpression(@"^\d{8}$", ErrorMessage = "LoginID must be exactly 8 digits.")]
    public string LoginID { get; set; }

    [Required, ForeignKey("Customer")]
    public int CustomerID { get; set; }
    public virtual Customer Customer { get; set; }

    [Required(ErrorMessage = "Password is required")]
    [Column(TypeName = "char(94)")]
    [StringLength(94)]
    public string PasswordHash { get; set; }
}
