
using System.ComponentModel.DataAnnotations;

namespace POS_Admin.Models
{
    public class CashierManagementViewModel
    {
        public List<CashierAccountViewModel> Cashiers { get; set; } = new();

        public CreateCashierFormViewModel NewCashier { get; set; } = new();

        // Success and error messages
        public string? SuccessMessage { get; set; }

        public string? ErrorMessage { get; set; }
    }

    public class CashierAccountViewModel
    {
        public string? UserId { get; set; }
        public string? FullName { get; set; }
        public string? Username { get; set; }
        public string? Role { get; set; }
        public string? Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool MustChangePassword { get; set; }
    }

    public class CreateCashierFormViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the password.")]
        [Compare(nameof(Password),
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class EditCashierFormViewModel
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;
    }

    public class ResetCashierPasswordFormViewModel
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the password.")]
        [Compare(nameof(NewPassword),
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class CashierManagementApiResponse
    {
        public string? Message { get; set; }
        public int TotalCashiers { get; set; }
        public List<CashierAccountViewModel> Cashiers { get; set; } = new();
    }
}
