using System.ComponentModel.DataAnnotations;


namespace McbaBankingWebApplication.ViewModel
{
    public class DepositViewModel
    {
        [Required]
        [Display(Name = "From Account")]
        public int AccountNumber { get; set; }

        [Required(ErrorMessage = "Deposit amount is required.")]
        [Range(0.01, 1_000_000, ErrorMessage = "Deposit amount must be between $0.01 and $1,000,000.")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [StringLength(30)]
        public string? Comment { get; set; }
    }
}
