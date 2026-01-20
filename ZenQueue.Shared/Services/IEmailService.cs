using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Shared.Services
{
    public interface IEmailService
    {
        Task SyncAsync(CancellationToken ct);
        Task<IReadOnlyList<Email>> GetNewEmailsAsync(CancellationToken ct);
        Task SendReplyAsync(Guid emailId, string body, CancellationToken ct);
        Task SendForwardAsync(Guid emailId, string to, string body, CancellationToken ct);
    }
}
