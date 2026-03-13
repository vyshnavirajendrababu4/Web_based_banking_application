using System.ComponentModel.DataAnnotations;

public class PayeeEditViewModel
{
    public int PayeeID { get; set; }

    [Required, StringLength(50)] public string Name { get; set; } = "";
    [Required, StringLength(50)] public string Address { get; set; } = "";
    [Required, StringLength(40)] public string City { get; set; } = "";

    [Required, StringLength(3)]
    [RegularExpression(@"^[A-Z]{2,3}$", ErrorMessage = "State must be 2–3 uppercase letters.")]
    public string State { get; set; } = "";

    [Required, StringLength(4)]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Postcode must be 4 digits.")]
    public string Postcode { get; set; } = "";

    [Required, StringLength(14)]
    [RegularExpression(@"^\(0\d\)\s\d{4}\s\d{4}$", ErrorMessage = "Phone must be like (03) 9000 0000.")]
    public string Phone { get; set; } = "";
}
