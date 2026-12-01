
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace POS_Admin.Models
{
    public class SalesTransactionViewModel
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("transactionNumber")]
        public string TransactionNumber { get; set; } = string.Empty;

        [JsonPropertyName("cashierId")]
        public string CashierId { get; set; } = string.Empty;

        [JsonPropertyName("cashierUsername")]
        public string CashierUsername { get; set; } = string.Empty;

        [JsonPropertyName("items")]
        public List<SalesTransactionItemViewModel> Items { get; set; } = new();

        [JsonPropertyName("totalAmount")]
        public decimal TotalAmount { get; set; }

        [JsonPropertyName("amountPaid")]
        public decimal AmountPaid { get; set; }

        [JsonPropertyName("change")]
        public decimal Change { get; set; }

        [JsonPropertyName("paymentMethod")]
        public string PaymentMethod { get; set; } = string.Empty;

        [JsonPropertyName("transactionDate")]
        public DateTime TransactionDate { get; set; }
    }

    public class SalesTransactionItemViewModel
    {
        [JsonPropertyName("productId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonPropertyName("productName")]
        public string ProductName { get; set; } = string.Empty;

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("subtotal")]
        public decimal Subtotal { get; set; }
    }
}
