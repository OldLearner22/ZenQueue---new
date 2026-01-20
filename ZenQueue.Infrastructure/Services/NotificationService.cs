using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        public Task NotifyAsync(string title, string message, CancellationToken ct)
        {
            // TODO: implement platform-specific notifications (MAUI / Web toasts)
            return Task.CompletedTask;
        }
    }
}
