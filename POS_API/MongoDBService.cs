
using MongoDB.Driver;
using POS_API.Models;

namespace POS_API.Services
{
    public class MongoDBService
    {
        private readonly IMongoDatabase _database;

        public IMongoClient Client { get; }

        public MongoDBService(IConfiguration configuration)
        {
            var connectionString =
                configuration["MongoDB:ConnectionString"];

            var databaseName =
                configuration["MongoDB:DatabaseName"];

            Client = new MongoClient(connectionString);

            _database = Client.GetDatabase(databaseName);
        }

        public IMongoCollection<T> GetCollection<T>(string name)
        {
            return _database.GetCollection<T>(name);
        }

        public IMongoCollection<User> Users =>
            _database.GetCollection<User>("users");
    }
}
