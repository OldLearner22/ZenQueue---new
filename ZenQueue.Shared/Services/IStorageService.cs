using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Shared.Services
{
    public interface IStorageService
    {
        // Email
        Task<Email?> GetEmailAsync(Guid id, CancellationToken ct);
        Task AddOrUpdateEmailAsync(Email email, CancellationToken ct);
        Task<IReadOnlyList<Email>> GetNewEmailsAsync(CancellationToken ct);

        // TriageItem
        Task AddTriageItemAsync(TriageItem item, CancellationToken ct);
        Task<IReadOnlyList<TriageItem>> GetPendingTriageAsync(CancellationToken ct);
        Task MarkTriagedAsync(Guid triageItemId, CancellationToken ct);

        // TaskMeta
        Task<TaskMeta?> GetTaskMetaByEmailAsync(Guid emailId, CancellationToken ct);
        Task<TaskMeta> UpsertTaskMetaAsync(TaskMeta meta, CancellationToken ct);
        Task<IReadOnlyList<TaskMeta>> GetAllTasksAsync(CancellationToken ct);
        Task DeleteTaskAsync(Guid taskId, CancellationToken ct);

        // LLMSuggestion
        Task AddLLMSuggestionAsync(LLMSuggestion suggestion, CancellationToken ct);
        Task<LLMSuggestion?> GetLLMSuggestionAsync(Guid id, CancellationToken ct);
    }
}
