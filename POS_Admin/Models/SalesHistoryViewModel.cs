
using System.Collections.Generic;

namespace POS_Admin.Models
{
    public class SalesHistoryViewModel
    {
        public List<SalesTransactionViewModel> Transactions { get; set; } = new();

        public decimal TotalSales { get; set; }

        public decimal TodaysSales { get; set; }

        public int TotalTransactions { get; set; }

        public string? ErrorMessage { get; set; }

        public List<ActivityLogViewModel> ActivityLogs { get; set; } = new();

        public string? ActivityLogsErrorMessage { get; set; }
    }
}
