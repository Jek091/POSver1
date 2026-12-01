
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace POS_Cashier.Models
{
    public class CashierProductsApiResponse
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("totalProducts")]
        public int TotalProducts { get; set; }

        [JsonPropertyName("products")]
        public List<CashierProduct> Products { get; set; } = new();
    }
}
