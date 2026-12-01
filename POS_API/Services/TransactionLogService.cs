
using MongoDB.Driver;
using POS_API.Models;

namespace POS_API.Services
{
    public class TransactionLogService
    {
        private readonly IMongoCollection<TransactionLog> _logs;

        public TransactionLogService(MongoDBService mongoDBService)
        {
            _logs = mongoDBService
                .GetCollection<TransactionLog>("transaction_logs");
        }

        // Save a log without a MongoDB transaction session.
        public async Task CreateAsync(TransactionLog log)
        {
            await _logs.InsertOneAsync(log);
        }

        // Save a log inside an existing MongoDB transaction.
        public async Task CreateAsync(
            IClientSessionHandle session,
            TransactionLog log)
        {
            await _logs.InsertOneAsync(session, log);
        }

        // Retrieve the latest activity logs.
        public async Task<List<TransactionLog>> GetAllAsync(
            int limit = 500)
        {
            return await _logs
                .Find(Builders<TransactionLog>.Filter.Empty)
                .SortByDescending(x => x.DateTime)
                .Limit(limit)
                .ToListAsync();
        }
    }
}
