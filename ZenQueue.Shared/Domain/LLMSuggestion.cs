using System;

namespace ZenQueue.Shared.Domain
{
    public class LLMSuggestion
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid EmailId { get; set; }
        public string Summary { get; set; } = string.Empty;
        public Quadrant? SuggestedQuadrant { get; set; }
        public string SuggestedActionsJson { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public Email? Email { get; set; }
    }
}
