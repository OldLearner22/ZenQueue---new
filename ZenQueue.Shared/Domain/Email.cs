using System;
using System.Collections.Generic;

namespace ZenQueue.Shared.Domain
{
    public class Email
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string ExternalId { get; set; } = string.Empty;
        public string AccountId { get; set; } = string.Empty;
        public string Sender { get; set; } = string.Empty;
        public string Recipients { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string BodyPreview { get; set; } = string.Empty;
        public string BodyHtml { get; set; } = string.Empty;
        public DateTimeOffset ReceivedAt { get; set; }
        public string ThreadId { get; set; } = string.Empty;

        public TaskMeta? TaskMeta { get; set; }
        public ICollection<LLMSuggestion> LLMSuggestions { get; set; } = new List<LLMSuggestion>();
    }
}
