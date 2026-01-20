using Microsoft.EntityFrameworkCore;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Infrastructure.Data
{
    public class ZenQueueDbContext : DbContext
    {
        public ZenQueueDbContext(DbContextOptions<ZenQueueDbContext> options) : base(options) { }

        public DbSet<Email> Emails { get; set; } = null!;
        public DbSet<TriageItem> TriageItems { get; set; } = null!;
        public DbSet<TaskMeta> TaskMetas { get; set; } = null!;
        public DbSet<LLMSuggestion> LLMSuggestions { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Email>(eb =>
            {
                eb.HasIndex(e => e.ExternalId);
                eb.HasIndex(e => e.AccountId);
                eb.HasIndex(e => e.ReceivedAt);

                eb.HasOne(e => e.TaskMeta).WithOne(tm => tm.Email).HasForeignKey<TaskMeta>(tm => tm.EmailId).IsRequired(false);
                eb.HasMany(e => e.LLMSuggestions).WithOne(s => s.Email).HasForeignKey(s => s.EmailId);
            });

            modelBuilder.Entity<TriageItem>(tb =>
            {
                tb.HasIndex(t => t.IsTriaged);
                tb.HasOne(t => t.Email).WithMany().HasForeignKey(t => t.EmailId);
            });

            modelBuilder.Entity<TaskMeta>(mb =>
            {
                mb.HasIndex(m => m.Quadrant);
                mb.HasIndex(m => m.DueAt);
                mb.HasIndex(m => m.Status);
            });
        }
    }
}
