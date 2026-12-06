
using System.Text.Json.Serialization;

namespace POS_Admin.Models
{
    public class DashboardViewModel
    {
        public decimal TodaysSales { get; set; }

        public int TotalTransactions { get; set; }

        public int TotalProducts { get; set; }

        public int ActiveCashiers { get; set; }

        public List<DashboardTransaction> RecentTransactions { get; set; }
            = new();

        public List<DashboardInventoryAlert> InventoryAlerts { get; set; } = new();

        public string? ErrorMessage { get; set; }
    }

    public class DashboardTransaction
    {
        public string TransactionNumber { get; set; } = "";

        public string CashierUsername { get; set; } = "";

        public decimal TotalAmount { get; set; }

        public string PaymentMethod { get; set; } = "";

        public DateTime TransactionDate { get; set; }
    }

    // API response models

    public class TransactionsApiResponse
    {
        [JsonPropertyName("transactions")]
        public List<TransactionApiModel> Transactions { get; set; }
            = new();
    }

    public class TransactionApiModel
    {
        [JsonPropertyName("transactionNumber")]
        public string TransactionNumber { get; set; } = "";

        [JsonPropertyName("cashierUsername")]
        public string CashierUsername { get; set; } = "";

        [JsonPropertyName("totalAmount")]
        public decimal TotalAmount { get; set; }

        [JsonPropertyName("paymentMethod")]
        public string PaymentMethod { get; set; } = "";

        [JsonPropertyName("transactionDate")]
        public DateTime TransactionDate { get; set; }
    }

    public class ProductsApiResponse
    {
        [JsonPropertyName("products")]
        public List<ProductApiModel> Products { get; set; } = new();
    }

    public class ProductApiModel
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("productName")]
        public string ProductName { get; set; } = "";

        [JsonPropertyName("status")]
        public string Status { get; set; } = "";
    }

    public class CashiersApiResponse
    {
        [JsonPropertyName("cashiers")]
        public List<CashierApiModel> Cashiers { get; set; } = new();
    }

    public class CashierApiModel
    {
        [JsonPropertyName("fullName")]
        public string FullName { get; set; } = "";

        [JsonPropertyName("username")]
        public string Username { get; set; } = "";

        [JsonPropertyName("status")]
        public string Status { get; set; } = "";
    }

    public class InventoryApiResponse
    {
        [JsonPropertyName("inventory")]
        public List<InventoryApiModel> Inventory { get; set; } = new();
    }

    public class InventoryApiModel
    {
        [JsonPropertyName("productId")]
        public string ProductId { get; set; } = "";

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("minimumStock")]
        public int MinimumStock { get; set; }

        [JsonPropertyName("expirationDate")]
        public DateTime? ExpirationDate { get; set; }
    }
    public class DashboardInventoryAlert
    {
        public string ProductId { get; set; } = "";

        public string ProductName { get; set; } = "";

        public string Message { get; set; } = "";

        public string AlertType { get; set; } = "";
    }
}
