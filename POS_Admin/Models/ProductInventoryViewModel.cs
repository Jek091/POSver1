
namespace POS_Admin.Models
{
    public class ProductInventoryViewModel
    {
        public List<ProductItemViewModel> Products { get; set; } = new();

        public List<InventoryBatchViewModel> Inventory { get; set; } = new();

        public List<ProductInventoryRowViewModel> ProductRows { get; set; } = new();

        public List<InventoryBatchViewModel> LowStockInventory { get; set; } = new();

        public List<InventoryBatchViewModel> ExpiredInventory { get; set; } = new();

        public string? SuccessMessage { get; set; }

        public string? ErrorMessage { get; set; }
    }

    public class ProductInventoryRowViewModel
    {
        public ProductItemViewModel Product { get; set; } = new();
        public int Quantity { get; set; }
        public int AvailableQuantity { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public DateTime? LastUpdated { get; set; }
        public bool IsLowStock { get; set; }
        public bool IsExpired { get; set; }
        public bool IsExpiringSoon { get; set; }
    }

}
