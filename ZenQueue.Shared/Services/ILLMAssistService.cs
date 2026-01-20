using System;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Shared.Services
{
    public interface ILLMAssistService
    {
        Task<LLMSuggestion?> GetSuggestionAsync(Guid emailId, CancellationToken ct);
        Task<bool> IsAvailableAsync(CancellationToken ct);
    }
}
