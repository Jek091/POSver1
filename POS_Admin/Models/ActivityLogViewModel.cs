
namespace POS_Admin.Models
{
    public class ActivityLogViewModel
    {
        public string? Id { get; set; }

        public string? TransactionId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime DateTime { get; set; }
    }
}
