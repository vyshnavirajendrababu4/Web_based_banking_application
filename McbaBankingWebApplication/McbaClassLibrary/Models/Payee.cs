using System.ComponentModel.DataAnnotations;
public class Payee
{
    [Key]  
    public int PayeeID { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    [Required, StringLength(50)]
    public string Address { get; set; } = "";

    [Required, StringLength(40)]
    public string City { get; set; } = "";

    [Required, StringLength(3)]
    [RegularExpression(@"^(VIC|NSW|QLD|SA|WA|TAS|NT|ACT)$",
        ErrorMessage = "State must be a valid Australian state/territory code.")]
    public string State { get; set; } = "";

    [Required, StringLength(4)]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Postcode must be 4 digits.")]
    public string Postcode { get; set; } = "";

    [Required, StringLength(14)]
    [RegularExpression(@"^\(0\d\) \d{4} \d{4}$",
        ErrorMessage = "Phone must be in the format: (0X) XXXX XXXX")]
    public string Phone { get; set; } = "";
}
