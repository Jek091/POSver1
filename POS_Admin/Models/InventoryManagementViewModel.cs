
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace POS_Admin.Models
{
    public class InventoryManagementViewModel
    {
        public List<InventoryBatchViewModel> Inventory { get; set; } = new();

        public List<InventoryBatchViewModel> LowStockInventory { get; set; } = new();

        public List<InventoryBatchViewModel> ExpiredInventory { get; set; } = new();

        public List<ProductItemViewModel> Products { get; set; } = new();

        public AddInventoryFormViewModel NewInventory { get; set; } = new();

        public string? SuccessMessage { get; set; }

        public string? ErrorMessage { get; set; }
    }

    public class InventoryBatchViewModel
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("productId")]
        public string ProductId { get; set; } = "";

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("minimumStock")]
        public int MinimumStock { get; set; }

        [JsonPropertyName("expirationDate")]
        public DateTime? ExpirationDate { get; set; }

        [JsonPropertyName("lastUpdated")]
        public DateTime LastUpdated { get; set; }

        public string ProductName { get; set; } = "Unknown Product";
    }

    public class InventoryListApiResponse
    {
        [JsonPropertyName("inventory")]
        public List<InventoryBatchViewModel> Inventory { get; set; } = new();
    }

    public class AddInventoryFormViewModel
    {
        [Required(ErrorMessage = "Please select a product.")]
        public string ProductId { get; set; } = "";

        [Range(1, 1000000, ErrorMessage = "Initial quantity must be at least 1.")]
        public int Quantity { get; set; }

        [Range(0, 1000000, ErrorMessage = "Minimum stock cannot be negative.")]
        public int MinimumStock { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ExpirationDate { get; set; }
    }

    public class InventoryUpdateFormViewModel
    {
        [Required]
        public string Id { get; set; } = "";

        [Range(0, 1000000, ErrorMessage = "Quantity cannot be negative.")]
        public int Quantity { get; set; }

        [Range(0, 1000000, ErrorMessage = "Minimum stock cannot be negative.")]
        public int MinimumStock { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ExpirationDate { get; set; }
    }

    public class RestockInventoryFormViewModel
    {
        [Required]
        public string Id { get; set; } = "";

        [Range(1, 1000000, ErrorMessage = "Restock quantity must be at least 1.")]
        public int Quantity { get; set; }
    }
}
