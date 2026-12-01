
using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class RestockInventoryRequest
    {
        [Range(1, 1000000)]
        public int Quantity { get; set; }
    }
}
