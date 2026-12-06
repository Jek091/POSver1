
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

            if (request.ExpirationDate.HasValue &&
                request.ExpirationDate.Value.Date < DateTime.UtcNow.Date)
            {
                return BadRequest(new { message = "Expiration date cannot be in the past." });
            }

            await collection.InsertOneAsync(product);

            var inventory = new Inventory
            {
                ProductId = product.Id!,
                Quantity = request.InitialQuantity,
                MinimumStock = 5,
                ExpirationDate = request.ExpirationDate,
                LastUpdated = DateTime.UtcNow
            };
            await _mongoDB.GetCollection<Inventory>("inventory").InsertOneAsync(inventory);

            await LogActivityAsync(
                "PRODUCT_ADDED",
                $"Admin added product '{product.ProductName}' with price ₱{product.Price:N2} and initial quantity {request.InitialQuantity}.");

            return Ok(new
            {
                message = "Product added successfully!",
                productId = product.Id,
                productName = product.ProductName,
                description = product.Description,
                price = product.Price,
                status = product.Status,
                createdAt = product.CreatedAt,
                initialQuantity = inventory.Quantity,
                expirationDate = inventory.ExpirationDate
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

            var collection = _mongoDB.GetCollection<Product>("products");
            var inventoryCollection = _mongoDB.GetCollection<Inventory>("inventory");
            var productName = request.ProductName.Trim();
            var description = request.Description?.Trim() ?? string.Empty;

            using var session = await _mongoDB.Client.StartSessionAsync();
            session.StartTransaction();

            try
            {
                var product = await collection
                    .Find(session, x => x.Id == id && x.Status != "Inactive")
                    .FirstOrDefaultAsync();

                if (product == null)
                {
                    await session.AbortTransactionAsync();
                    return NotFound(new { message = "Product not found." });
                }

                var duplicateProduct = await collection
                    .Find(session, x =>
                        x.Id != id &&
                        x.ProductName.ToLower() == productName.ToLower() &&
                        x.Status != "Inactive")
                    .FirstOrDefaultAsync();

                if (duplicateProduct != null)
                {
                    await session.AbortTransactionAsync();
                    return Conflict(new { message = "Another product already uses this name." });
                }

                var update = Builders<Product>.Update
                    .Set(x => x.ProductName, productName)
                    .Set(x => x.Description, description)
                    .Set(x => x.Price, request.Price);

                await collection.UpdateOneAsync(
                    session,
                    x => x.Id == id && x.Status != "Inactive",
                    update);

                if (request.Quantity.HasValue)
                {
                    var batches = await inventoryCollection
                        .Find(session, x => x.ProductId == id)
                        .ToListAsync();
                    var difference = request.Quantity.Value - batches.Sum(x => x.Quantity);

                    if (difference > 0)
                    {
                        await inventoryCollection.InsertOneAsync(
                            session,
                            new Inventory
                            {
                                ProductId = id,
                                Quantity = difference,
                                MinimumStock = 5,
                                LastUpdated = DateTime.UtcNow
                            });
                    }
                    else if (difference < 0)
                    {
                        var unitsToRemove = -difference;
                        var reductionOrder = batches
                            .Where(x => x.Quantity > 0)
                            .OrderByDescending(x => x.ExpirationDate ?? DateTime.MaxValue)
                            .ThenByDescending(x => x.LastUpdated)
                            .ToList();

                        foreach (var batch in reductionOrder)
                        {
                            if (unitsToRemove == 0) break;

                            var amount = Math.Min(batch.Quantity, unitsToRemove);
                            await inventoryCollection.UpdateOneAsync(
                                session,
                                x => x.Id == batch.Id,
                                Builders<Inventory>.Update
                                    .Inc(x => x.Quantity, -amount)
                                    .Set(x => x.LastUpdated, DateTime.UtcNow));
                            unitsToRemove -= amount;
                        }
                    }
                }

                await session.CommitTransactionAsync();
            }
            catch
            {
                if (session.IsInTransaction)
                    await session.AbortTransactionAsync();
                throw;
            }

            await LogActivityAsync(
                "PRODUCT_UPDATED",
                request.Quantity.HasValue
                    ? $"Admin updated product '{productName}' (ID: {id}), price ₱{request.Price:N2}, and total quantity {request.Quantity.Value}."
                    : $"Admin updated product '{productName}' (ID: {id}). New price: ₱{request.Price:N2}.");

            return Ok(new
            {
                message = "Product updated successfully!",
                productId = id,
                productName = productName,
                description,
                price = request.Price,
                quantity = request.Quantity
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
