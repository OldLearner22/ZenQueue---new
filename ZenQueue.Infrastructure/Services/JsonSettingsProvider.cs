using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace ZenQueue.Infrastructure.Services
{
    /// <summary>
    /// Settings data model for JSON persistence
    /// </summary>
    public class SettingsModel
    {
        public string LlmBaseUrl { get; set; } = "http://localhost:11434";
        public string ImapHost { get; set; } = string.Empty;
        public int ImapPort { get; set; } = 993;
        public string ImapEmail { get; set; } = string.Empty;
        public string ImapPassword { get; set; } = string.Empty;
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpEmail { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
        public int SyncIntervalMinutes { get; set; } = 15;
        public bool EmailSyncEnabled { get; set; } = false;
    }

    /// <summary>
    /// JSON file-based settings storage
    /// </summary>
    public class JsonSettingsProvider
    {
        private readonly string _settingsPath;
        private SettingsModel _model;
        private readonly object _lock = new object();

        public JsonSettingsProvider(string settingsPath)
        {
            _settingsPath = settingsPath;
            _model = LoadSettings();
        }

        public SettingsModel GetSettings()
        {
            lock (_lock)
            {
                return _model;
            }
        }

        public void UpdateSettings(SettingsModel model)
        {
            lock (_lock)
            {
                _model = model;
                SaveSettings();
            }
        }

        private SettingsModel LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    var json = File.ReadAllText(_settingsPath);
                    var model = JsonSerializer.Deserialize<SettingsModel>(json);
                    return model ?? GetDefaults();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading settings: {ex.Message}");
            }

            return GetDefaults();
        }

        private void SaveSettings()
        {
            try
            {
                var directory = Path.GetDirectoryName(_settingsPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(_model, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_settingsPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving settings: {ex.Message}");
            }
        }

        private static SettingsModel GetDefaults()
        {
            return new SettingsModel
            {
                LlmBaseUrl = "http://localhost:11434",
                ImapHost = string.Empty,
                ImapPort = 993,
                ImapEmail = string.Empty,
                ImapPassword = string.Empty,
                SmtpHost = string.Empty,
                SmtpPort = 587,
                SmtpEmail = string.Empty,
                SmtpPassword = string.Empty,
                SyncIntervalMinutes = 15,
                EmailSyncEnabled = false
            };
        }
    }
}
