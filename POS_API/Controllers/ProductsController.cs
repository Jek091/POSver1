
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using POS_API.DTOs;
using POS_API.Models;
using POS_API.Services;
using System.Security.Claims;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin", Policy = "PasswordChanged")]
    public class ProductsController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;
        private readonly TransactionLogService _transactionLogService;

        public ProductsController(
            MongoDBService mongoDB,
            TransactionLogService transactionLogService)
        {
            _mongoDB = mongoDB;
            _transactionLogService = transactionLogService;
        }

        private async Task LogActivityAsync(
            string action,
            string description)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new InvalidOperationException(
                    "Authenticated user ID was not found.");
            }

            await _transactionLogService.CreateAsync(
                new TransactionLog
                {
                    UserId = userId,
                    Username = User.Identity?.Name ?? "Unknown",
                    Action = action,
                    Description = description,
                    DateTime = DateTime.UtcNow
                });
        }

        // 1. ADD PRODUCT
        [HttpPost]
        public async Task<IActionResult> AddProduct(
            [FromBody] AddProductRequest request)
        {
            var collection =
                _mongoDB.GetCollection<Product>("products");

            string productName = request.ProductName.Trim();

            var existingProduct = await collection
                .Find(x =>
                    x.ProductName.ToLower() == productName.ToLower()
                    && x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (existingProduct != null)
            {
                return Conflict(new
                {
                    message = "Product already exists."
                });
            }

            var product = new Product
            {
                ProductName = productName,
                Description = request.Description.Trim(),
                Price = request.Price,
                CreatedAt = DateTime.UtcNow,
                Status = "Active"
            };

            await collection.InsertOneAsync(product);

            await LogActivityAsync(
                "PRODUCT_ADDED",
                $"Admin added product '{product.ProductName}' with price ₱{product.Price:N2}.");

            return Ok(new
            {
                message = "Product added successfully!",
                productId = product.Id,
                productName = product.ProductName,
                description = product.Description,
                price = product.Price,
                status = product.Status,
                createdAt = product.CreatedAt
            });
        }

        // 2. VIEW ALL ACTIVE PRODUCTS
        [HttpGet]
        public async Task<IActionResult> GetAllProducts()
        {
            var collection =
                _mongoDB.GetCollection<Product>("products");

            var filter = Builders<Product>.Filter.Ne(
                x => x.Status, "Inactive");

            var products = await collection
                .Find(filter)
                .SortBy(x => x.ProductName)
                .ToListAsync();

            return Ok(new
            {
                message = "Products retrieved successfully!",
                totalProducts = products.Count,
                products = products
            });
        }

        // 3. VIEW ONE PRODUCT
        [HttpGet("{id}")]
        public async Task<IActionResult> GetProductById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid product ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Product>("products");

            var product = await collection
                .Find(x => x.Id == id && x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    message = "Product not found."
                });
            }

            return Ok(product);
        }

        // 4. UPDATE PRODUCT
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(
            string id,
            [FromBody] UpdateProductRequest request)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid product ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Product>("products");

            var product = await collection
                .Find(x => x.Id == id && x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    message = "Product not found."
                });
            }

            string productName = request.ProductName.Trim();

            var duplicateProduct = await collection
                .Find(x =>
                    x.Id != id &&
                    x.ProductName.ToLower() == productName.ToLower() &&
                    x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (duplicateProduct != null)
            {
                return Conflict(new
                {
                    message = "Another product already uses this name."
                });
            }

            var update = Builders<Product>.Update
                .Set(x => x.ProductName, productName)
                .Set(x => x.Description, request.Description.Trim())
                .Set(x => x.Price, request.Price);

            await collection.UpdateOneAsync(
                x => x.Id == id && x.Status != "Inactive",
                update
            );

            await LogActivityAsync(
                "PRODUCT_UPDATED",
                $"Admin updated product '{productName}' (ID: {id}). New price: ₱{request.Price:N2}.");

            return Ok(new
            {
                message = "Product updated successfully!",
                productId = id,
                productName = productName,
                description = request.Description.Trim(),
                price = request.Price
            });
        }

        // 5. DEACTIVATE PRODUCT (SOFT DELETE)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid product ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Product>("products");

            var product = await collection
                .Find(x => x.Id == id && x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    message = "Product not found."
                });
            }

            var update = Builders<Product>.Update
                .Set(x => x.Status, "Inactive");

            await collection.UpdateOneAsync(
                x => x.Id == id && x.Status != "Inactive",
                update
            );

            await LogActivityAsync(
                "PRODUCT_DEACTIVATED",
                $"Admin deactivated product '{product.ProductName}' (ID: {id}).");

            return Ok(new
            {
                message = "Product deactivated successfully!",
                productId = id,
                productName = product.ProductName,
                status = "Inactive"
            });
        }
    }
}
