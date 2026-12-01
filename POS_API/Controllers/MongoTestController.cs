using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using POS_API.Services;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class MongoTestController : ControllerBase
    {
        private readonly MongoDBService _mongoDB;

        public MongoTestController(MongoDBService mongoDB)
        {
            _mongoDB = mongoDB;
        }

        [HttpGet]
        public IActionResult TestConnection()
        {
            try
            {
                var collection =
                    _mongoDB.GetCollection<BsonDocument>("users");

                var count = collection.CountDocuments(
                    FilterDefinition<BsonDocument>.Empty
                );

                return Ok(new
                {
                    message = "MongoDB connection successful!",
                    database = "POS_DB",
                    collection = "users",
                    totalUsers = count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "MongoDB connection failed.",
                    error = ex.Message
                });
            }
        }
    }
}
