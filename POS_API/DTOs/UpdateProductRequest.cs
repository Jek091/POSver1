
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class UpdateProductRequest
    {
        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal Price { get; set; }

        [Range(0, 1000000)]
        public int? Quantity { get; set; }
    }
}
