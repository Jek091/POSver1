
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class UpdateCashierStatusRequest
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }
}
