
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace POS_API.Models
{
    public class Transaction
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("transactionNumber")]
        public string TransactionNumber { get; set; } = string.Empty;

        [BsonElement("cashierId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string CashierId { get; set; } = string.Empty;

        [BsonElement("cashierUsername")]
        public string CashierUsername { get; set; } = string.Empty;

        [BsonElement("items")]
        public List<TransactionItem> Items { get; set; } = new();

        [BsonElement("totalAmount")]
        public decimal TotalAmount { get; set; }

        [BsonElement("vatAmount")]
        public decimal VatAmount { get; set; }

        [BsonElement("amountPaid")]
        public decimal AmountPaid { get; set; }

        [BsonElement("change")]
        public decimal Change { get; set; }

        [BsonElement("paymentMethod")]
        public string PaymentMethod { get; set; } = string.Empty;

        [BsonElement("transactionDate")]
        public DateTime TransactionDate { get; set; }
    }

    public class TransactionItem
    {
        [BsonElement("productId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string ProductId { get; set; } = string.Empty;

        [BsonElement("productName")]
        public string ProductName { get; set; } = string.Empty;

        [BsonElement("quantity")]
        public int Quantity { get; set; }

        [BsonElement("price")]
        public decimal Price { get; set; }

        [BsonElement("subtotal")]
        public decimal Subtotal { get; set; }
    }
}
