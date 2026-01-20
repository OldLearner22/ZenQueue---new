using System;

namespace ZenQueue.Shared.Domain
{
    public class TaskMeta
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid EmailId { get; set; }
        public bool Urgent { get; set; }
        public bool Important { get; set; }
        public Quadrant Quadrant { get; set; }
        public DateTimeOffset? DueAt { get; set; }
        public string? DelegatedTo { get; set; }
        public TaskStatus Status { get; set; } = TaskStatus.New;
        public string? Notes { get; set; }

        public Email? Email { get; set; }
    }
}
