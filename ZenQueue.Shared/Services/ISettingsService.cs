using System.Threading.Tasks;

namespace ZenQueue.Shared.Services
{
    public interface ISettingsService
    {
        // LLM Settings
        Task<string> GetLlmBaseUrlAsync();
        Task SetLlmBaseUrlAsync(string url);

        // IMAP Settings
        Task<string> GetImapHostAsync();
        Task SetImapHostAsync(string host);

        Task<int> GetImapPortAsync();
        Task SetImapPortAsync(int port);

        Task<string> GetImapEmailAsync();
        Task SetImapEmailAsync(string email);

        Task<string> GetImapPasswordAsync();
        Task SetImapPasswordAsync(string password);

        // SMTP Settings
        Task<string> GetSmtpHostAsync();
        Task SetSmtpHostAsync(string host);

        Task<int> GetSmtpPortAsync();
        Task SetSmtpPortAsync(int port);

        Task<string> GetSmtpEmailAsync();
        Task SetSmtpEmailAsync(string email);

        Task<string> GetSmtpPasswordAsync();
        Task SetSmtpPasswordAsync(string password);

        // Sync Settings
        Task<int> GetSyncIntervalMinutesAsync();
        Task SetSyncIntervalMinutesAsync(int minutes);

        Task<bool> GetEmailSyncEnabledAsync();
        Task SetEmailSyncEnabledAsync(bool enabled);
    }
}
