using System;

namespace ZenQueue.Shared.Domain
{
    public class TriageItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid EmailId { get; set; }
        public bool IsTriaged { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public Email? Email { get; set; }
    }
}
