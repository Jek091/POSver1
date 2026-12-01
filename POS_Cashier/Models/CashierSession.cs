
namespace POS_Cashier.Models
{
    public static class CashierSession
    {
        public static string? Token { get; set; }
        public static string? UserId { get; set; }
        public static string? FullName { get; set; }
        public static string? Username { get; set; }
        public static string? Role { get; set; }

        public static bool MustChangePassword { get; set; }

        public static void Clear()
        {
            Token = null;
            UserId = null;
            FullName = null;
            Username = null;
            Role = null;
            MustChangePassword = false;
        }
    }
}
