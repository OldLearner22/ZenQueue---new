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
    public class QuadrantService : IQuadrantService
    {
        private readonly ZenQueueDbContext _db;

        public QuadrantService(ZenQueueDbContext db) => _db = db;

        public Quadrant ComputeQuadrant(bool urgent, bool important)
        {
            if (urgent && important) return Quadrant.DoNow;
            if (!urgent && important) return Quadrant.Schedule;
            if (urgent && !important) return Quadrant.Delegate;
            return Quadrant.Eliminate;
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
                existing.Urgent = meta.Urgent;
                existing.Important = meta.Important;
                existing.Quadrant = meta.Quadrant;
                existing.DueAt = meta.DueAt;
                existing.DelegatedTo = meta.DelegatedTo;
                existing.Status = meta.Status;
                existing.Notes = meta.Notes;
            }

            await _db.SaveChangesAsync(ct);
            return meta;
        }

        public async Task<IReadOnlyList<TaskMeta>> GetByQuadrantAsync(Quadrant quadrant, CancellationToken ct)
        {
            return await _db.TaskMetas.Where(tm => tm.Quadrant == quadrant).ToListAsync(ct);
        }

        public async Task<IReadOnlyList<TaskMeta>> GetTodayAsync(CancellationToken ct)
        {
            var today = DateTimeOffset.UtcNow.Date;
            return await _db.TaskMetas.Where(tm => tm.DueAt.HasValue && tm.DueAt.Value.Date == today).ToListAsync(ct);
        }

        public async Task<IReadOnlyList<TaskMeta>> GetWaitingOnAsync(CancellationToken ct)
        {
            return await _db.TaskMetas.Where(tm => tm.Status == ZenQueue.Shared.Domain.TaskStatus.WaitingOn).ToListAsync(ct);
        }
    }
}
