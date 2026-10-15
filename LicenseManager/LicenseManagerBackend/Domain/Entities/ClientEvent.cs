using System;
using System.Text.Json.Serialization;

namespace LicenseManagerBackend.Domain.Entities
{
    public class ClientEvent
    {
        public long ClientEventId { get; set; }
        public long ClientId { get; set; }
        public DateTime EventDate { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;

        [JsonIgnore]
        public Client Client { get; set; } = null!;
    }
}
