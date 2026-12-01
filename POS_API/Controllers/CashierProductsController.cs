
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using POS_API.Models;
using POS_API.Services;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Cashier", Policy = "PasswordChanged")]
    public class CashierProductsController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;

        public CashierProductsController(MongoDBService mongoDB)
        {
            _mongoDB = mongoDB;
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableProducts()
        {
            var productsCollection =
                _mongoDB.GetCollection<Product>("products");

            var inventoryCollection =
                _mongoDB.GetCollection<Inventory>("inventory");

            // Retrieve active products.
            var products = await productsCollection
                .Find(x => x.Status != "Inactive")
                .SortBy(x => x.ProductName)
                .ToListAsync();

            // Retrieve stock that is available for sale.
            var today = DateTime.UtcNow.Date;

            var inventoryFilter =
                Builders<Inventory>.Filter.And(
                    Builders<Inventory>.Filter.Gt(
                        x => x.Quantity, 0),

                    Builders<Inventory>.Filter.Or(
                        Builders<Inventory>.Filter.Eq(
                            x => x.ExpirationDate, null),

                        Builders<Inventory>.Filter.Gte(
                            x => x.ExpirationDate, today)
                    )
                );

            var inventory = await inventoryCollection
                .Find(inventoryFilter)
                .ToListAsync();

            // Calculate available stock per product.
            var stockLookup = inventory
                .GroupBy(x => x.ProductId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(x => x.Quantity)
                );

            var result = products.Select(product => new
            {
                productId = product.Id,
                productName = product.ProductName,
                description = product.Description,
                price = product.Price,

                availableQuantity =
                    stockLookup.TryGetValue(
                        product.Id ?? "",
                        out int quantity)
                        ? quantity
                        : 0
            }).ToList();

            return Ok(new
            {
                message = "Cashier products retrieved successfully!",
                totalProducts = result.Count,
                products = result
            });
        }
    }
}
