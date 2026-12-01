
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace POS_Admin.Models
{
    public class SalesHistoryApiResponse
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("totalTransactions")]
        public int TotalTransactions { get; set; }

        [JsonPropertyName("transactions")]
        public List<SalesTransactionViewModel> Transactions { get; set; } = new();
    }
}
