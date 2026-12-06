using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class AddProductRequest
    {
        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "Initial quantity must be between 0 and 1,000,000.")]
        public int InitialQuantity { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ExpirationDate { get; set; }
    }
}
