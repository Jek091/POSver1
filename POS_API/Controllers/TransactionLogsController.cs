using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using POS_API.Models;
using POS_API.Services;

namespace POS_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin", Policy = "PasswordChanged")]
    public class TransactionLogsController : ControllerBase
    {
        private readonly IMongoCollection<TransactionLog> _logs;

        public TransactionLogsController(MongoDBService mongoDBService)
        {
            _logs = mongoDBService
                .GetCollection<TransactionLog>("transaction_logs");
        }

        // GET: api/TransactionLogs
        [HttpGet]
        public async Task<IActionResult> GetAllLogs()
        {
            var logs = await _logs
                .Find(_ => true)
                .SortByDescending(x => x.DateTime)
                .ToListAsync();

            return Ok(logs);
        }

        // GET: api/TransactionLogs/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetLogById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest(new
                {
                    message = "Invalid log ID."
                });
            }

            var log = await _logs
                .Find(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (log == null)
            {
                return NotFound(new
                {
                    message = "Transaction log not found."
                });
            }

            return Ok(log);
        }

        // GET: api/TransactionLogs/action/SALE_COMPLETED
        [HttpGet("action/{action}")]
        public async Task<IActionResult> GetLogsByAction(string action)
        {
            var logs = await _logs
                .Find(x => x.Action == action)
                .SortByDescending(x => x.DateTime)
                .ToListAsync();

            return Ok(logs);
        }
    }
}
