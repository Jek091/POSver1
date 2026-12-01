
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace POS_Cashier.Models
{
    public class CreateTransactionRequest
    {
        [JsonPropertyName("items")]
        public List<TransactionItemRequest> Items { get; set; } = new();

        [JsonPropertyName("paymentMethod")]
        public string PaymentMethod { get; set; } = "Cash";

        [JsonPropertyName("amountPaid")]
        public decimal AmountPaid { get; set; }
    }

    public class TransactionItemRequest
    {
        [JsonPropertyName("productId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }
    }
}
