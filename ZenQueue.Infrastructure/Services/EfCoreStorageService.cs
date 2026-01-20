using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ZenQueue.Infrastructure.Data;
using ZenQueue.Shared.Domain;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure.Services
{
    public class EfCoreStorageService : IStorageService
    {
        private readonly ZenQueueDbContext _db;

        public EfCoreStorageService(ZenQueueDbContext db) => _db = db;

        public async Task<Email?> GetEmailAsync(Guid id, CancellationToken ct)
        {
            return await _db.Emails.FindAsync(new object[] { id }, ct);
        }

        public async Task AddOrUpdateEmailAsync(Email email, CancellationToken ct)
        {
            var existing = await _db.Emails.FirstOrDefaultAsync(e => e.Id == email.Id, ct);
            if (existing == null)
            {
                _db.Emails.Add(email);
            }
            else
            {
                _db.Entry(existing).CurrentValues.SetValues(email);
            }

            await _db.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<Email>> GetNewEmailsAsync(CancellationToken ct)
        {
            // Simplified: return emails received in the last 7 days that don't have a triage item
            var cutoff = DateTimeOffset.UtcNow.AddDays(-7);
            var triagedEmailIds = await _db.TriageItems.Where(t => t.IsTriaged).Select(t => t.EmailId).ToListAsync(ct);
            return await _db.Emails.Where(e => e.ReceivedAt >= cutoff && !triagedEmailIds.Contains(e.Id)).ToListAsync(ct);
        }

        public async Task AddTriageItemAsync(TriageItem item, CancellationToken ct)
        {
            _db.TriageItems.Add(item);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<TriageItem>> GetPendingTriageAsync(CancellationToken ct)
        {
            return await _db.TriageItems.Include(t => t.Email).Where(t => !t.IsTriaged).ToListAsync(ct);
        }

        public async Task MarkTriagedAsync(Guid triageItemId, CancellationToken ct)
        {
            var item = await _db.TriageItems.FindAsync(new object[] { triageItemId }, ct);
            if (item != null)
            {
                item.IsTriaged = true;
                await _db.SaveChangesAsync(ct);
            }
        }

        public async Task<TaskMeta?> GetTaskMetaByEmailAsync(Guid emailId, CancellationToken ct)
        {
            return await _db.TaskMetas.FirstOrDefaultAsync(m => m.EmailId == emailId, ct);
        }

        public async Task<TaskMeta> UpsertTaskMetaAsync(TaskMeta meta, CancellationToken ct)
        {
            var existing = await _db.TaskMetas.FirstOrDefaultAsync(m => m.EmailId == meta.EmailId, ct);
            if (existing == null)
            {
                meta.Id = Guid.NewGuid();
                _db.TaskMetas.Add(meta);
            }
            else
            {
                _db.Entry(existing).CurrentValues.SetValues(meta);
            }

            await _db.SaveChangesAsync(ct);
            return meta;
        }

        public async Task<IReadOnlyList<TaskMeta>> GetAllTasksAsync(CancellationToken ct)
        {
            return await _db.TaskMetas.Include(m => m.Email).ToListAsync(ct);
        }

        public async Task DeleteTaskAsync(Guid taskId, CancellationToken ct)
        {
            var task = await _db.TaskMetas.FindAsync(new object[] { taskId }, ct);
            if (task != null)
            {
                _db.TaskMetas.Remove(task);
                await _db.SaveChangesAsync(ct);
            }
        }

        public async Task AddLLMSuggestionAsync(LLMSuggestion suggestion, CancellationToken ct)
        {
            _db.LLMSuggestions.Add(suggestion);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<LLMSuggestion?> GetLLMSuggestionAsync(Guid id, CancellationToken ct)
        {
            return await _db.LLMSuggestions.FindAsync(new object[] { id }, ct);
        }
    }
}
