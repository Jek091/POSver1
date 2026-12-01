
namespace POS_Admin.Models
{
    public class ProductInventoryViewModel
    {
        public List<ProductItemViewModel> Products { get; set; } = new();

        public List<InventoryBatchViewModel> Inventory { get; set; } = new();

        public List<InventoryBatchViewModel> LowStockInventory { get; set; } = new();

        public List<InventoryBatchViewModel> ExpiredInventory { get; set; } = new();

        public string? SuccessMessage { get; set; }

        public string? ErrorMessage { get; set; }
    }
}
