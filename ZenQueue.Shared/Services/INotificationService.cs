using System.Threading;
using System.Threading.Tasks;

namespace ZenQueue.Shared.Services
{
    public interface INotificationService
    {
        Task NotifyAsync(string title, string message, CancellationToken ct);
    }
}
