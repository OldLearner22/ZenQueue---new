using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Shared.Services
{
    public interface ITriageService
    {
        Task<IReadOnlyList<TriageItem>> GetPendingTriageAsync(CancellationToken ct);
        Task MarkTriagedAsync(Guid triageItemId, CancellationToken ct);
    }
}
