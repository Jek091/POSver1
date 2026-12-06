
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
    public class InventoryController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;
        private readonly TransactionLogService _transactionLogService;

        public InventoryController(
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

        // 1. ADD INVENTORY BATCH
        [HttpPost]
        public async Task<IActionResult> AddInventory(
            [FromBody] AddInventoryRequest request)
        {
            if (!ObjectId.TryParse(request.ProductId, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid product ID."
                });
            }

            if (request.Quantity <= 0)
            {
                return BadRequest(new
                {
                    message = "Initial stock quantity must be greater than zero."
                });
            }

            var products =
                _mongoDB.GetCollection<Product>("products");

            var product = await products
                .Find(x => x.Id == request.ProductId &&
                           x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    message = "Active product not found."
                });
            }

            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var inventory = new Inventory
            {
                ProductId = request.ProductId,
                Quantity = request.Quantity,
                MinimumStock = request.MinimumStock,
                ExpirationDate = request.ExpirationDate,
                LastUpdated = DateTime.UtcNow
            };

            await collection.InsertOneAsync(inventory);

            await LogActivityAsync(
                "STOCK_ADDED",
                $"Admin added {request.Quantity} units of '{product.ProductName}'. Inventory batch ID: {inventory.Id}.");

            return Ok(new
            {
                message = "Inventory added successfully!",
                inventoryId = inventory.Id,
                productId = inventory.ProductId,
                productName = product.ProductName,
                quantity = inventory.Quantity,
                minimumStock = inventory.MinimumStock,
                expirationDate = inventory.ExpirationDate,
                lastUpdated = inventory.LastUpdated
            });
        }

        // 2. VIEW ALL INVENTORY
        [HttpGet]
        public async Task<IActionResult> GetAllInventory()
        {
            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var inventory = await collection
                .Find(FilterDefinition<Inventory>.Empty)
                .SortBy(x => x.ProductId)
                .ToListAsync();

            return Ok(new
            {
                message = "Inventory retrieved successfully!",
                totalRecords = inventory.Count,
                inventory = inventory
            });
        }

        // 3. VIEW INVENTORY BY PRODUCT
        [HttpGet("product/{productId}")]
        public async Task<IActionResult> GetInventoryByProduct(
            string productId)
        {
            if (!ObjectId.TryParse(productId, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid product ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var inventory = await collection
                .Find(x => x.ProductId == productId)
                .ToListAsync();

            return Ok(new
            {
                message = "Product inventory retrieved successfully!",
                productId = productId,
                totalBatches = inventory.Count,
                inventory = inventory
            });
        }

        // Set a product's total stock while retaining each existing expiry record.
        [HttpPut("product/{productId}/quantity")]
        public async Task<IActionResult> UpdateProductQuantity(
            string productId,
            [FromBody] UpdateProductQuantityRequest request)
        {
            if (!ObjectId.TryParse(productId, out _))
            {
                return BadRequest(new { message = "Invalid product ID." });
            }

            var products = _mongoDB.GetCollection<Product>("products");
            var product = await products
                .Find(x => x.Id == productId && x.Status != "Inactive")
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new { message = "Active product not found." });
            }

            var inventoryCollection = _mongoDB.GetCollection<Inventory>("inventory");
            using var session = await _mongoDB.Client.StartSessionAsync();
            session.StartTransaction();

            try
            {
                var batches = await inventoryCollection
                    .Find(session, x => x.ProductId == productId)
                    .ToListAsync();
                var currentQuantity = batches.Sum(x => x.Quantity);
                var difference = request.Quantity - currentQuantity;

                if (difference > 0)
                {
                    await inventoryCollection.InsertOneAsync(
                        session,
                        new Inventory
                        {
                            ProductId = productId,
                            Quantity = difference,
                            MinimumStock = 5,
                            LastUpdated = DateTime.UtcNow
                        });
                }
                else if (difference < 0)
                {
                    var unitsToRemove = -difference;
                    // Preserve earlier-expiring stock for checkout's FEFO deduction.
                    var reductionOrder = batches
                        .Where(x => x.Quantity > 0)
                        .OrderByDescending(x => x.ExpirationDate ?? DateTime.MaxValue)
                        .ThenByDescending(x => x.LastUpdated)
                        .ToList();

                    foreach (var batch in reductionOrder)
                    {
                        if (unitsToRemove == 0) break;

                        var amount = Math.Min(batch.Quantity, unitsToRemove);
                        var update = Builders<Inventory>.Update
                            .Inc(x => x.Quantity, -amount)
                            .Set(x => x.LastUpdated, DateTime.UtcNow);

                        await inventoryCollection.UpdateOneAsync(
                            session,
                            x => x.Id == batch.Id,
                            update);
                        unitsToRemove -= amount;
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
                "STOCK_QUANTITY_ADJUSTED",
                $"Admin changed total stock for '{product.ProductName}' from the recorded quantity to {request.Quantity} units.");

            return Ok(new
            {
                message = "Product quantity updated successfully!",
                productId,
                quantity = request.Quantity
            });
        }

        // 4. UPDATE INVENTORY BATCH
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInventory(
            string id,
            [FromBody] UpdateInventoryRequest request)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid inventory ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var inventory = await collection
                .Find(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (inventory == null)
            {
                return NotFound(new
                {
                    message = "Inventory record not found."
                });
            }

            var update = Builders<Inventory>.Update
                .Set(x => x.Quantity, request.Quantity)
                .Set(x => x.MinimumStock, request.MinimumStock)
                .Set(x => x.ExpirationDate, request.ExpirationDate)
                .Set(x => x.LastUpdated, DateTime.UtcNow);

            await collection.UpdateOneAsync(
                x => x.Id == id,
                update
            );

            await LogActivityAsync(
                "STOCK_UPDATED",
                $"Admin updated inventory batch {id}. New quantity: {request.Quantity}; minimum stock: {request.MinimumStock}.");

            return Ok(new
            {
                message = "Inventory updated successfully!",
                inventoryId = id,
                quantity = request.Quantity,
                minimumStock = request.MinimumStock,
                expirationDate = request.ExpirationDate
            });
        }

        // 5. RESTOCK INVENTORY
        [HttpPatch("{id}/restock")]
        public async Task<IActionResult> RestockInventory(
            string id,
            [FromBody] RestockInventoryRequest request)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid inventory ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var update = Builders<Inventory>.Update
                .Inc(x => x.Quantity, request.Quantity)
                .Set(x => x.LastUpdated, DateTime.UtcNow);

            var result = await collection.UpdateOneAsync(
                x => x.Id == id,
                update
            );

            if (result.MatchedCount == 0)
            {
                return NotFound(new
                {
                    message = "Inventory record not found."
                });
            }

            var updatedInventory = await collection
                .Find(x => x.Id == id)
                .FirstOrDefaultAsync();

            await LogActivityAsync(
                "STOCK_RESTOCKED",
                $"Admin restocked inventory batch {id} by {request.Quantity} units. New quantity: {updatedInventory!.Quantity}.");

            return Ok(new
            {
                message = "Inventory restocked successfully!",
                inventoryId = id,
                quantityAdded = request.Quantity, 
                newQuantity = updatedInventory!.Quantity
            });
        }

        // 6. VIEW LOW STOCK
        [HttpGet("low-stock")]
        public async Task<IActionResult> GetLowStock()
        {
            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var filter = Builders<Inventory>.Filter.Where(
                x => x.Quantity < 5
            );

            var inventory = await collection
                .Find(filter)
                .ToListAsync();

            return Ok(new
            {
                message = "Low stock records retrieved successfully!",
                totalLowStockRecords = inventory.Count,
                inventory = inventory
            });
        }

        // 7. VIEW EXPIRED INVENTORY
        [HttpGet("expired")]
        public async Task<IActionResult> GetExpiredInventory()
        {
            var collection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var today = DateTime.UtcNow.Date;

            var filter = Builders<Inventory>.Filter.Lt(
                x => x.ExpirationDate,
                today
            );

            var inventory = await collection
                .Find(filter)
                .ToListAsync();

            return Ok(new
            {
                message = "Expired inventory retrieved successfully!",
                totalExpiredRecords = inventory.Count,
                inventory = inventory
            });
        }
    }
}
