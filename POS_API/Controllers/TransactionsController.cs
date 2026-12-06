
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
    [Authorize(Policy = "PasswordChanged")]
    public class TransactionsController : ControllerBase
    {
      private readonly MongoDBService _mongoDB;
private readonly TransactionLogService _transactionLogService;

public TransactionsController(
    MongoDBService mongoDB,
    TransactionLogService transactionLogService)
{
    _mongoDB = mongoDB;
    _transactionLogService = transactionLogService;
}

        // 1. CREATE / PROCESS TRANSACTION
        [HttpPost]
        [Authorize(Roles = "Cashier")]
        public async Task<IActionResult> CreateTransaction(
            [FromBody] CreateTransactionRequest request)
        {
            var cashierId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            var cashierUsername =
                User.Identity?.Name;

            if (string.IsNullOrEmpty(cashierId) ||
                !ObjectId.TryParse(cashierId, out _))
            {
                return Unauthorized(new
                {
                    message = "Invalid cashier account."
                });
            }

            if (request.Items == null || request.Items.Count == 0)
            {
                return BadRequest(new
                {
                    message = "Please add at least one product."
                });
            }

            // Validate product IDs and quantities
            foreach (var item in request.Items)
            {
                if (!ObjectId.TryParse(item.ProductId, out _))
                {
                    return BadRequest(new
                    {
                        message = "One or more product IDs are invalid."
                    });
                }

                if (item.Quantity <= 0)
                {
                    return BadRequest(new
                    {
                        message = "Product quantity must be greater than zero."
                    });
                }
            }

            var paymentMethod = request.PaymentMethod.Trim();

            var validPaymentMethods = new[]
            {
                "Cash",
                "GCash",
                "Card"
            };

            var selectedMethod = validPaymentMethods.FirstOrDefault(
                x => x.Equals(
                    paymentMethod,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (selectedMethod == null)
            {
                return BadRequest(new
                {
                    message = "Invalid payment method. Use Cash, GCash, or Card."
                });
            }

            // Combine duplicate product entries
            var groupedItems = request.Items
                .GroupBy(x => x.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(x => x.Quantity)
                })
                .ToList();

            var products =
                _mongoDB.GetCollection<Product>("products");

            var inventoryCollection =
                _mongoDB.GetCollection<Inventory>("inventory");

            var transactionCollection =
                _mongoDB.GetCollection<Transaction>("transactions");

            using var session =
                await _mongoDB.Client.StartSessionAsync();

            session.StartTransaction();

            try
            {
                var transactionItems = new List<TransactionItem>();

                var stockDeductions =
                    new List<(string InventoryId, int Quantity)>();

                decimal subtotalAmount = 0;

                var today = DateTime.UtcNow.Date;

                // CHECK PRODUCTS AND AVAILABLE INVENTORY
                foreach (var item in groupedItems)
                {
                    var product = await products
                        .Find(
                            session,
                            x => x.Id == item.ProductId &&
                                 x.Status != "Inactive"
                        )
                        .FirstOrDefaultAsync();

                    if (product == null)
                    {
                        await session.AbortTransactionAsync();

                        return NotFound(new
                        {
                            message = "A selected product was not found or is inactive.",
                            productId = item.ProductId
                        });
                    }

                    var inventoryFilter =
                        Builders<Inventory>.Filter.And(
                            Builders<Inventory>.Filter.Eq(
                                x => x.ProductId,
                                item.ProductId
                            ),
                            Builders<Inventory>.Filter.Gt(
                                x => x.Quantity,
                                0
                            ),
                            Builders<Inventory>.Filter.Or(
                                Builders<Inventory>.Filter.Eq(
                                    x => x.ExpirationDate,
                                    null
                                ),
                                Builders<Inventory>.Filter.Gte(
                                    x => x.ExpirationDate,
                                    today
                                )
                            )
                        );

                    var batches = await inventoryCollection
                        .Find(session, inventoryFilter)
                        .ToListAsync();

                    // Earliest expiration date first.
                    // Non-expiring batches are used last.
                    batches = batches
                        .OrderBy(
                            x => x.ExpirationDate ?? DateTime.MaxValue
                        )
                        .ThenBy(x => x.Id)
                        .ToList();

                    var availableQuantity =
                        batches.Sum(x => x.Quantity);

                    if (availableQuantity < item.Quantity)
                    {
                        await session.AbortTransactionAsync();

                        return BadRequest(new
                        {
                            message = "Insufficient stock.",
                            productName = product.ProductName,
                            requestedQuantity = item.Quantity,
                            availableQuantity = availableQuantity
                        });
                    }

                    int remainingQuantity = item.Quantity;

                    foreach (var batch in batches)
                    {
                        if (remainingQuantity <= 0)
                            break;

                        int quantityToDeduct = Math.Min(
                            batch.Quantity,
                            remainingQuantity
                        );

                        stockDeductions.Add((
                            batch.Id!,
                            quantityToDeduct
                        ));

                        remainingQuantity -= quantityToDeduct;
                    }

                    decimal subtotal =
                        product.Price * item.Quantity;

                    subtotalAmount += subtotal;

                    transactionItems.Add(new TransactionItem
                    {
                        ProductId = product.Id!,
                        ProductName = product.ProductName,
                        Quantity = item.Quantity,
                        Price = product.Price,
                        Subtotal = subtotal
                    });
                }

                decimal vatAmount = decimal.Round(
                    subtotalAmount * 0.12m,
                    2,
                    MidpointRounding.AwayFromZero);
                decimal totalAmount = subtotalAmount + vatAmount;

                // CHECK PAYMENT
                if (request.AmountPaid < totalAmount)
                {
                    await session.AbortTransactionAsync();

                    return BadRequest(new
                    {
                        message = "Insufficient payment.",
                        totalAmount = totalAmount,
                        amountPaid = request.AmountPaid
                    });
                }

                if (selectedMethod != "Cash" &&
                    request.AmountPaid != totalAmount)
                {
                    await session.AbortTransactionAsync();

                    return BadRequest(new
                    {
                        message = "For GCash and Card, payment must exactly match the total amount.",
                        totalAmount = totalAmount
                    });
                }

                decimal change = selectedMethod == "Cash"
                    ? request.AmountPaid - totalAmount
                    : 0;

                // DEDUCT INVENTORY
                foreach (var deduction in stockDeductions)
                {
                    var deductionFilter =
                        Builders<Inventory>.Filter.And(
                            Builders<Inventory>.Filter.Eq(
                                x => x.Id,
                                deduction.InventoryId
                            ),
                            Builders<Inventory>.Filter.Gte(
                                x => x.Quantity,
                                deduction.Quantity
                            )
                        );

                    var update =
                        Builders<Inventory>.Update
                            .Inc(
                                x => x.Quantity,
                                -deduction.Quantity
                            )
                            .Set(
                                x => x.LastUpdated,
                                DateTime.UtcNow
                            );

                    var result = await inventoryCollection.UpdateOneAsync(
                        session,
                        deductionFilter,
                        update
                    );

                    if (result.MatchedCount == 0)
                    {
                        throw new InvalidOperationException(
                            "Inventory changed while processing the sale. Please try again."
                        );
                    }
                }

                // CREATE TRANSACTION DOCUMENT
                var transaction = new Transaction
                {
                    TransactionNumber =
                        "TXN-" +
                        DateTime.UtcNow.ToString("yyyyMMddHHmmss") +
                        "-" +
                        Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),

                    CashierId = cashierId,
                    CashierUsername = cashierUsername ?? "",
                    Items = transactionItems,
                    VatAmount = vatAmount,
                    TotalAmount = totalAmount,
                    AmountPaid = request.AmountPaid,
                    Change = change,
                    PaymentMethod = selectedMethod,
                    TransactionDate = DateTime.UtcNow
                };

                await transactionCollection.InsertOneAsync(session, transaction );

                // CREATE TRANSACTION LOG
                await _transactionLogService.CreateAsync(
                    session,
                    new TransactionLog
                    {
                        TransactionId = transaction.Id,
                        UserId = cashierId,
                        Username = cashierUsername ?? "",
                        Action = "SALE_COMPLETED",
                        Description = $"Cashier {cashierUsername} completed a transaction worth ₱{totalAmount:N2}",
                        DateTime = DateTime.UtcNow
                    }
                );

                // SAVE EVERYTHING
                await session.CommitTransactionAsync();

                return Ok(new
                {
                    message = "Transaction completed successfully!",
                    transactionId = transaction.Id,
                    transactionNumber = transaction.TransactionNumber,
                    cashier = transaction.CashierUsername,
                    items = transaction.Items,
                    vatAmount = transaction.VatAmount,
                    totalAmount = transaction.TotalAmount,
                    amountPaid = transaction.AmountPaid,
                    change = transaction.Change,
                    paymentMethod = transaction.PaymentMethod,
                    transactionDate = transaction.TransactionDate
                });
            }
            catch (Exception)
            {
                try
                {
                    if (session.IsInTransaction)
                    {
                        await session.AbortTransactionAsync();
                    }
                }
                catch
                {
                    // Preserve the original error.
                }

                return StatusCode(500, new
                {
                    message = "Transaction failed. No sale was completed. Please try again."
                });
            }
        }

        // 2. VIEW ALL TRANSACTIONS (ADMIN ONLY)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllTransactions()
        {
            var collection =
                _mongoDB.GetCollection<Transaction>("transactions");

            var transactions = await collection
                .Find(FilterDefinition<Transaction>.Empty)
                .SortByDescending(x => x.TransactionDate)
                .ToListAsync();

            return Ok(new
            {
                message = "Transactions retrieved successfully!",
                totalTransactions = transactions.Count,
                transactions = transactions
            });
        }

        // 3. VIEW MY TRANSACTIONS (CASHIER ONLY)
        [HttpGet("my-transactions")]
        [Authorize(Roles = "Cashier")]
        public async Task<IActionResult> GetMyTransactions()
        {
            var cashierId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            var collection =
                _mongoDB.GetCollection<Transaction>("transactions");

            var transactions = await collection
                .Find(x => x.CashierId == cashierId)
                .SortByDescending(x => x.TransactionDate)
                .ToListAsync();

            return Ok(new
            {
                message = "Your transactions retrieved successfully!",
                totalTransactions = transactions.Count,
                transactions = transactions
            });
        }

        // 4. VIEW ONE TRANSACTION
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTransactionById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid transaction ID."
                });
            }

            var collection =
                _mongoDB.GetCollection<Transaction>("transactions");

            var transaction = await collection
                .Find(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (transaction == null)
            {
                return NotFound(new
                {
                    message = "Transaction not found."
                });
            }

            // Cashiers can only view their own transactions.
            if (User.IsInRole("Cashier"))
            {
                var cashierId =
                    User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (transaction.CashierId != cashierId)
                {
                    return Forbid();
                }
            }

            return Ok(transaction);
        }
    }
}
