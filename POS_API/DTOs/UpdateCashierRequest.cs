
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class UpdateCashierRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;
    }
}
