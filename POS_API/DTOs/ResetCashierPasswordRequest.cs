
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class ResetCashierPasswordRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
