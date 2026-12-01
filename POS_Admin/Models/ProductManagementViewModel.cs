using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace POS_Admin.Models
{
    public class ProductManagementViewModel
    {
        public List<ProductItemViewModel> Products { get; set; } = new();

        public ProductFormViewModel NewProduct { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }
    }

    public class ProductFormViewModel
    {
        [Required(ErrorMessage = "Product name is required.")]
        [StringLength(100)]
        public string ProductName { get; set; } = "";

        [StringLength(500)]
        public string Description { get; set; } = "";

        [Range(0.01, 999999999,
            ErrorMessage = "Price must be greater than zero.")]
        public decimal Price { get; set; }
    }

    public class EditProductViewModel : ProductFormViewModel
    {
        [Required]
        public string Id { get; set; } = "";
    }

    public class ProductItemViewModel
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("productName")]
        public string ProductName { get; set; } = "";

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = "";
    }

    public class ProductListApiResponse
    {
        [JsonPropertyName("products")]
        public List<ProductItemViewModel> Products { get; set; } = new();
    }

    public class ProductApiMessage
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}