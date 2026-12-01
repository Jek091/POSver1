
namespace POS_Admin.Models
{
    public class SalesHistoryTransactionViewModel
    {
        public string? Id { get; set; }

        public string TransactionNumber { get; set; } = string.Empty;

        public string CashierId { get; set; } = string.Empty;

        public string CashierUsername { get; set; } = string.Empty;

        public List<SalesHistoryTransactionItemViewModel> Items { get; set; } = new();

        public decimal TotalAmount { get; set; }

        public decimal AmountPaid { get; set; }

        public decimal Change { get; set; }

        public string PaymentMethod { get; set; } = string.Empty;

        public DateTime TransactionDate { get; set; }
    }
}
