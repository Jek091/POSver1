
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class CreateTransactionRequest
    {
        [Required]
        [MinLength(1)]
        public List<TransactionItemRequest> Items { get; 
            set; 
        } = new();

        [Required]
        public string PaymentMethod { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "9999999.99")]
        public decimal AmountPaid { get; set; }
    }

    public class TransactionItemRequest
    {
        [Required]
        public string ProductId { get; set; } = string.Empty;

        [Range(1, 1000000)]
        public int Quantity { get; set; }
    }
}
