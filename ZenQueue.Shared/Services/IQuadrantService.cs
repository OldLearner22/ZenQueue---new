using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Shared.Services
{
    public interface IQuadrantService
    {
        Quadrant ComputeQuadrant(bool urgent, bool important);
        Task<TaskMeta> UpsertTaskMetaAsync(TaskMeta meta, CancellationToken ct);
        Task<IReadOnlyList<TaskMeta>> GetByQuadrantAsync(Quadrant quadrant, CancellationToken ct);
        Task<IReadOnlyList<TaskMeta>> GetTodayAsync(CancellationToken ct);
        Task<IReadOnlyList<TaskMeta>> GetWaitingOnAsync(CancellationToken ct);
    }
}
