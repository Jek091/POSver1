
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class AddInventoryRequest
    {
        [Required]
        public string ProductId { get; set; } = string.Empty;

        [Range(0, 1000000)]
        public int Quantity { get; set; }

        [Range(0, 1000000)]
        public int MinimumStock { get; set; }

        public DateTime? ExpirationDate { get; set; }
    }
}
