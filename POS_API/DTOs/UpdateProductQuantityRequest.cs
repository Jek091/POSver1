using System.ComponentModel.DataAnnotations;

namespace POS_API.DTOs
{
    public class UpdateProductQuantityRequest
    {
        [Range(0, 1000000)]
        public int Quantity { get; set; }

    }
}
