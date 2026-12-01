using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace POS_API.Models
{
    public class TransactionLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("transactionId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? TransactionId { get; set; }

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonElement("username")]
        public string Username { get; set; } = string.Empty;

        [BsonElement("action")]
        public string Action { get; set; } = string.Empty;

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("dateTime")]
        public DateTime DateTime { get; set; }
    }
}
