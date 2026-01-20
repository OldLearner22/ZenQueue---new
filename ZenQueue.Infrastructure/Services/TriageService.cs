using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure.Services
{
    public class TriageService : ITriageService
    {
        private readonly IStorageService _storage;

        public TriageService(IStorageService storage)
        {
            _storage = storage;
        }

        public async Task<IReadOnlyList<TriageItem>> GetPendingTriageAsync(CancellationToken ct)
        {
            return await _storage.GetPendingTriageAsync(ct);
        }

        public async Task MarkTriagedAsync(Guid triageItemId, CancellationToken ct)
        {
            await _storage.MarkTriagedAsync(triageItemId, ct);
        }
    }
}
