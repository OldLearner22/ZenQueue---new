using System.Threading.Tasks;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure.Services
{
    /// <summary>
    /// Settings service with JSON file persistence
    /// </summary>
    public class SettingsService : ISettingsService
    {
        private readonly JsonSettingsProvider _provider;

        public SettingsService(string? settingsPath = null)
        {
            // Use AppData folder if no path provided
            settingsPath ??= Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ZenQueue",
                "settings.json"
            );

            _provider = new JsonSettingsProvider(settingsPath);
        }

        public Task<string> GetLlmBaseUrlAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.LlmBaseUrl ?? "");
        }

        public Task SetLlmBaseUrlAsync(string url)
        {
            var settings = _provider.GetSettings();
            settings.LlmBaseUrl = url ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<string> GetImapHostAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.ImapHost ?? "");
        }

        public Task SetImapHostAsync(string host)
        {
            var settings = _provider.GetSettings();
            settings.ImapHost = host ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<int> GetImapPortAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.ImapPort);
        }

        public Task SetImapPortAsync(int port)
        {
            var settings = _provider.GetSettings();
            settings.ImapPort = port;
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<string> GetImapEmailAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.ImapEmail ?? "");
        }

        public Task SetImapEmailAsync(string email)
        {
            var settings = _provider.GetSettings();
            settings.ImapEmail = email ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<string> GetImapPasswordAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.ImapPassword ?? "");
        }

        public Task SetImapPasswordAsync(string password)
        {
            var settings = _provider.GetSettings();
            settings.ImapPassword = password ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<string> GetSmtpHostAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.SmtpHost ?? "");
        }

        public Task SetSmtpHostAsync(string host)
        {
            var settings = _provider.GetSettings();
            settings.SmtpHost = host ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<int> GetSmtpPortAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.SmtpPort);
        }

        public Task SetSmtpPortAsync(int port)
        {
            var settings = _provider.GetSettings();
            settings.SmtpPort = port;
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<string> GetSmtpEmailAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.SmtpEmail ?? "");
        }

        public Task SetSmtpEmailAsync(string email)
        {
            var settings = _provider.GetSettings();
            settings.SmtpEmail = email ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<string> GetSmtpPasswordAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.SmtpPassword ?? "");
        }

        public Task SetSmtpPasswordAsync(string password)
        {
            var settings = _provider.GetSettings();
            settings.SmtpPassword = password ?? "";
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<int> GetSyncIntervalMinutesAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.SyncIntervalMinutes);
        }

        public Task SetSyncIntervalMinutesAsync(int minutes)
        {
            var settings = _provider.GetSettings();
            settings.SyncIntervalMinutes = minutes;
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }

        public Task<bool> GetEmailSyncEnabledAsync()
        {
            var settings = _provider.GetSettings();
            return Task.FromResult(settings.EmailSyncEnabled);
        }

        public Task SetEmailSyncEnabledAsync(bool enabled)
        {
            var settings = _provider.GetSettings();
            settings.EmailSyncEnabled = enabled;
            _provider.UpdateSettings(settings);
            return Task.CompletedTask;
        }
    }
}
