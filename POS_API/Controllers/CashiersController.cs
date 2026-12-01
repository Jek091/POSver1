
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS_API.DTOs;
using POS_API.Models;
using POS_API.Services;
using MongoDB.Driver;
using System.Security.Claims;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin", Policy = "PasswordChanged")]
    public class CashiersController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;
        private readonly TransactionLogService _transactionLogService;

        public CashiersController(
            MongoDBService mongoDB,
            TransactionLogService transactionLogService)
        {
            _mongoDB = mongoDB;
            _transactionLogService = transactionLogService;
        }

        // GET ALL CASHIER ACCOUNTS
        [HttpGet]
        public async Task<IActionResult> GetAllCashiers()
        {
            var cashiers = await _mongoDB.Users
                .Find(x => x.Role == "Cashier")
                .SortBy(x => x.FullName)
                .ToListAsync();

            var result = cashiers.Select(x => new
            {
                userId = x.Id,
                fullName = x.FullName,
                username = x.Username,
                role = x.Role,
                status = x.Status,
                createdAt = x.CreatedAt,
                mustChangePassword = x.MustChangePassword
            }).ToList();

            return Ok(new
            {
                message = "Cashier accounts retrieved successfully!",
                totalCashiers = result.Count,
                cashiers = result
            });
        }

        // CREATE CASHIER ACCOUNT
        [HttpPost]
        public async Task<IActionResult> CreateCashier(
            [FromBody] CreateCashierRequest request)
        {
            var username = request.Username.Trim();

            var existingUser = await _mongoDB.Users
                .Find(x => x.Username == username)
                .FirstOrDefaultAsync();

            if (existingUser != null)
            {
                return Conflict(new
                {
                    message = "Username already exists."
                });
            }

            var cashier = new User
            {
                FullName = request.FullName.Trim(),
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                    request.Password),
                Role = "Cashier",
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                MustChangePassword = true
            };

            await _mongoDB.Users.InsertOneAsync(cashier);

            await LogActionAsync(
                "CASHIER_CREATED",
                $"Created cashier account '{cashier.Username}'.");

            return Ok(new
            {
                message = "Cashier account created successfully!",
                userId = cashier.Id,
                fullName = cashier.FullName,
                username = cashier.Username,
                role = cashier.Role,
                status = cashier.Status,
                mustChangePassword = cashier.MustChangePassword
            });
        }

        // EDIT CASHIER INFORMATION
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCashier(
            string id,
            [FromBody] UpdateCashierRequest request)
        {
            var cashier = await _mongoDB.Users
                .Find(x => x.Id == id && x.Role == "Cashier")
                .FirstOrDefaultAsync();

            if (cashier == null)
            {
                return NotFound(new
                {
                    message = "Cashier account not found."
                });
            }

            var newUsername = request.Username.Trim();

            var existingUser = await _mongoDB.Users
                .Find(x => x.Username == newUsername && x.Id != id)
                .FirstOrDefaultAsync();

            if (existingUser != null)
            {
                return Conflict(new
                {
                    message = "Username already exists."
                });
            }

            var oldUsername = cashier.Username;

            cashier.FullName = request.FullName.Trim();
            cashier.Username = newUsername;

            await _mongoDB.Users.ReplaceOneAsync(
                x => x.Id == id && x.Role == "Cashier",
                cashier);

            await LogActionAsync(
                "CASHIER_UPDATED",
                $"Updated cashier '{oldUsername}' to '{cashier.Username}'.");

            return Ok(new
            {
                message = "Cashier information updated successfully!",
                userId = cashier.Id,
                fullName = cashier.FullName,
                username = cashier.Username,
                status = cashier.Status
            });
        }

        // ACTIVATE OR DEACTIVATE CASHIER
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateCashierStatus(
            string id,
            [FromBody] UpdateCashierStatusRequest request)
        {
            var newStatus = request.Status.Trim();

            if (!newStatus.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
                !newStatus.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "Status must be Active or Inactive."
                });
            }

            var cashier = await _mongoDB.Users
                .Find(x => x.Id == id && x.Role == "Cashier")
                .FirstOrDefaultAsync();

            if (cashier == null)
            {
                return NotFound(new
                {
                    message = "Cashier account not found."
                });
            }

            cashier.Status = newStatus.Equals(
                "Active", StringComparison.OrdinalIgnoreCase)
                ? "Active"
                : "Inactive";

            await _mongoDB.Users.ReplaceOneAsync(
                x => x.Id == id && x.Role == "Cashier",
                cashier);

            await LogActionAsync(
                cashier.Status == "Active"
                    ? "CASHIER_ACTIVATED"
                    : "CASHIER_DEACTIVATED",
                $"Changed cashier '{cashier.Username}' status to {cashier.Status}.");

            return Ok(new
            {
                message = $"Cashier account {cashier.Status.ToLower()} successfully!",
                userId = cashier.Id,
                username = cashier.Username,
                status = cashier.Status
            });
        }

        // RESET CASHIER PASSWORD
        [HttpPost("{id}/reset-password")]
        public async Task<IActionResult> ResetCashierPassword(
            string id,
            [FromBody] ResetCashierPasswordRequest request)
        {
            var cashier = await _mongoDB.Users
                .Find(x => x.Id == id && x.Role == "Cashier")
                .FirstOrDefaultAsync();

            if (cashier == null)
            {
                return NotFound(new
                {
                    message = "Cashier account not found."
                });
            }

            cashier.PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                request.NewPassword);

            cashier.MustChangePassword = true;

            await _mongoDB.Users.ReplaceOneAsync(
                x => x.Id == id && x.Role == "Cashier",
                cashier);

            await LogActionAsync(
                "CASHIER_PASSWORD_RESET",
                $"Reset password for cashier '{cashier.Username}'.");

            return Ok(new
            {
                message = "Cashier password reset successfully. The cashier must change the password on next login."
            });
        }

        // RECORD ADMIN ACTION IN TRANSACTION LOGS
        private async Task LogActionAsync(
            string action,
            string description)
        {
            var adminId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(adminId))
            {
                throw new InvalidOperationException(
                    "Authenticated Admin ID was not found.");
            }

            var adminUsername = User.Identity?.Name ?? "Unknown";

            await _transactionLogService.CreateAsync(
                new TransactionLog
                {
                    UserId = adminId,
                    Username = adminUsername,
                    Action = action,
                    Description = description,
                    DateTime = DateTime.UtcNow
                });
        }
    }
}
