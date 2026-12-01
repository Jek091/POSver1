
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using POS_API.DTOs;
using POS_API.Services;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LoginController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;
        private readonly JwtService _jwtService;

        public LoginController(
            MongoDBService mongoDB,
            JwtService jwtService)
        {
            _mongoDB = mongoDB;
            _jwtService = jwtService;
        }

        [HttpPost]
        public async Task<IActionResult> Login(
            [FromBody] LoginRequest request)
        {
            // Find user in MongoDB
            var user = await _mongoDB.Users
                .Find(x => x.Username == request.Username)
                .FirstOrDefaultAsync();

            // Check if account exists
            if (user == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid username or password."
                });
            }

            // Check account status
            if (user.Status != "Active")
            {
                return Unauthorized(new
                {
                    message = "Your account is inactive."
                });
            }

            // Verify password
            bool passwordValid = BCrypt.Net.BCrypt.Verify(
                request.Password,
                user.PasswordHash
            );

            if (!passwordValid)
            {
                return Unauthorized(new
                {
                    message = "Invalid username or password."
                });
            }

            // Generate JWT token
            string token = _jwtService.GenerateToken(user);

            // Return successful login
            return Ok(new
            {
                message = "Login successful!",
                token = token,
                userId = user.Id,
                fullName = user.FullName,
                username = user.Username,
                role = user.Role,
                mustChangePassword = user.MustChangePassword
            });
        }
    }
}
