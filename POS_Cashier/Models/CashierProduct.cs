
using System.Text.Json.Serialization;

namespace POS_Cashier.Models
{
    public class CashierProduct
    {
        [JsonPropertyName("productId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonPropertyName("productName")]
        public string ProductName { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("availableQuantity")]
        public int AvailableQuantity { get; set; }
    }
}
