
namespace POS_Admin.Models
{
    public class ActivityLogsApiResponse
    {
        public string? Message { get; set; }

        public int TotalLogs { get; set; }

        public List<ActivityLogViewModel> Logs { get; set; } = new();
    }
}
