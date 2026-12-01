
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS_API.DTOs;
using POS_API.Services;
using MongoDB.Driver;
using System.Security.Claims;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChangePasswordController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;

        public ChangePasswordController(MongoDBService mongoDB)
        {
            _mongoDB = mongoDB;
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(
            [FromBody] ChangePasswordRequest request)
        {
            // Get the logged-in user's ID from the token
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            // Find the logged-in user
            var user = await _mongoDB.Users
                .Find(x => x.Id == userId)
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            // Verify current password
            bool passwordValid = BCrypt.Net.BCrypt.Verify(
                request.CurrentPassword,
                user.PasswordHash
            );

            if (!passwordValid)
            {
                return BadRequest(new
                {
                    message = "Current password is incorrect."
                });
            }

            // Prevent using the same password
            if (request.CurrentPassword == request.NewPassword)
            {
                return BadRequest(new
                {
                    message = "New password must be different."
                });
            }

            // Hash the new password
            var newPasswordHash =
                BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            var update = Builders<POS_API.Models.User>.Update
                .Set(x => x.PasswordHash, newPasswordHash)
                .Set(x => x.MustChangePassword, false);

            await _mongoDB.Users.UpdateOneAsync(
                x => x.Id == userId,
                update
            );

            return Ok(new
            {
                message = "Password changed successfully!",
                mustChangePassword = false
            });
        }
    }
}
