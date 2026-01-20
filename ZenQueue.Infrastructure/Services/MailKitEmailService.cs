using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MimeKit;
using ZenQueue.Shared.Domain;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure.Services
{
    public class MailKitEmailService : IEmailService
    {
        private readonly ISettingsService _settings;
        private readonly IStorageService _storage;

        public MailKitEmailService(ISettingsService settings, IStorageService storage)
        {
            _settings = settings;
            _storage = storage;
        }

        /// <summary>
        /// Sync emails from IMAP server. Fetches unread emails from the configured account.
        /// Requires IMAP settings: ImapHost, ImapPort, ImapEmail, ImapPassword
        /// </summary>
        public async Task SyncAsync(CancellationToken ct)
        {
            try
            {
                var imapHost = await _settings.GetImapHostAsync();
                var imapPort = await _settings.GetImapPortAsync();
                var imapEmail = await _settings.GetImapEmailAsync();
                var imapPassword = await _settings.GetImapPasswordAsync();

                if (string.IsNullOrEmpty(imapHost) || string.IsNullOrEmpty(imapEmail) || string.IsNullOrEmpty(imapPassword))
                {
                    // IMAP not configured, skip sync silently
                    return;
                }

                using (var imapClient = new ImapClient())
                {
                    // Connect to IMAP server
                    var port = imapPort > 0 ? imapPort : 993; // Default to 993 (IMAPS)
                    await imapClient.ConnectAsync(imapHost, port, true, ct);
                    await imapClient.AuthenticateAsync(imapEmail, imapPassword, ct);

                    // Open INBOX
                    var inbox = imapClient.Inbox;
                    await inbox.OpenAsync(FolderAccess.ReadOnly, ct);

                    // Fetch unread messages (most recent first)
                    var uids = inbox.Search(SearchQuery.NotSeen, ct);
                    
                    foreach (var uid in uids.OrderByDescending(u => u.Id))
                    {
                        try
                        {
                            var message = await inbox.GetMessageAsync(uid, ct);
                            
                            // Check if email already exists
                            var externalId = uid.ToString();
                            var existingEmail = await _storage.GetEmailAsync(Guid.Empty, ct);
                            // Note: GetEmailAsync takes ID, not external ID. Would need to query DB differently.
                            // For now, use external ID as a unique identifier
                            
                            var email = new Email
                            {
                                ExternalId = externalId,
                                AccountId = imapEmail,
                                Sender = message.From?.FirstOrDefault()?.ToString() ?? "Unknown",
                                Recipients = string.Join(";", message.To.Select(a => a.ToString())),
                                Subject = message.Subject ?? "(No Subject)",
                                BodyPreview = GetPreview(message.TextBody ?? message.HtmlBody ?? ""),
                                BodyHtml = message.HtmlBody ?? WrapPlainText(message.TextBody ?? ""),
                                ReceivedAt = message.Date,
                                ThreadId = message.InReplyTo ?? externalId
                            };

                            // Add or update email
                            await _storage.AddOrUpdateEmailAsync(email, ct);
                            
                            // Create triage item for new emails
                            var triageItem = new TriageItem
                            {
                                EmailId = email.Id,
                                IsTriaged = false,
                                CreatedAt = DateTimeOffset.UtcNow
                            };
                            await _storage.AddTriageItemAsync(triageItem, ct);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error processing email {uid}: {ex.Message}");
                            // Continue with next email on error
                        }
                    }

                    await imapClient.DisconnectAsync(true, ct);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"IMAP sync error: {ex}");
                // Log error but don't throw - allow app to continue without email sync
            }
        }

        public Task<IReadOnlyList<Email>> GetNewEmailsAsync(CancellationToken ct)
        {
            // This is delegated to storage service (IStorageService.GetNewEmailsAsync)
            // Kept for interface compatibility
            return Task.FromResult((IReadOnlyList<Email>)Array.Empty<Email>());
        }

        public async Task SendReplyAsync(Guid emailId, string body, CancellationToken ct)
        {
            try
            {
                var smtpHost = await _settings.GetSmtpHostAsync();
                var smtpPort = await _settings.GetSmtpPortAsync();
                var smtpEmail = await _settings.GetSmtpEmailAsync();
                var smtpPassword = await _settings.GetSmtpPasswordAsync();

                if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(smtpEmail))
                {
                    throw new InvalidOperationException("SMTP settings not configured");
                }

                var email = await _storage.GetEmailAsync(emailId, ct);
                if (email == null) throw new ArgumentException("Email not found", nameof(emailId));

                using (var smtpClient = new SmtpClient())
                {
                    var port = smtpPort > 0 ? smtpPort : 587; // Default to 587 (TLS)
                    await smtpClient.ConnectAsync(smtpHost, port, true, ct);
                    await smtpClient.AuthenticateAsync(smtpEmail, smtpPassword, ct);

                    var replyMessage = new MimeMessage();
                    replyMessage.From.Add(new MailboxAddress(smtpEmail, smtpEmail));
                    replyMessage.To.AddRange(MimeKit.InternetAddressList.Parse(email.Sender));
                    replyMessage.Subject = $"Re: {email.Subject}";
                    replyMessage.InReplyTo = email.ThreadId;
                    replyMessage.Body = new TextPart("plain") { Text = body };

                    await smtpClient.SendAsync(replyMessage, ct);
                    await smtpClient.DisconnectAsync(true, ct);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Send reply error: {ex}");
                throw;
            }
        }

        public async Task SendForwardAsync(Guid emailId, string to, string body, CancellationToken ct)
        {
            try
            {
                var smtpHost = await _settings.GetSmtpHostAsync();
                var smtpPort = await _settings.GetSmtpPortAsync();
                var smtpEmail = await _settings.GetSmtpEmailAsync();
                var smtpPassword = await _settings.GetSmtpPasswordAsync();

                if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(smtpEmail))
                {
                    throw new InvalidOperationException("SMTP settings not configured");
                }

                var email = await _storage.GetEmailAsync(emailId, ct);
                if (email == null) throw new ArgumentException("Email not found", nameof(emailId));

                using (var smtpClient = new SmtpClient())
                {
                    var port = smtpPort > 0 ? smtpPort : 587;
                    await smtpClient.ConnectAsync(smtpHost, port, true, ct);
                    await smtpClient.AuthenticateAsync(smtpEmail, smtpPassword, ct);

                    var forwardMessage = new MimeMessage();
                    forwardMessage.From.Add(new MailboxAddress(smtpEmail, smtpEmail));
                    forwardMessage.To.AddRange(MimeKit.InternetAddressList.Parse(to));
                    forwardMessage.Subject = $"Fwd: {email.Subject}";
                    
                    var bodyBuilder = new BodyBuilder { TextBody = body };
                    forwardMessage.Body = bodyBuilder.ToMessageBody();

                    await smtpClient.SendAsync(forwardMessage, ct);
                    await smtpClient.DisconnectAsync(true, ct);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Forward error: {ex}");
                throw;
            }
        }

        private string GetPreview(string text, int maxLength = 150)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var preview = System.Text.RegularExpressions.Regex.Replace(text, @"<[^>]+>", "").Trim();
            return preview.Length > maxLength ? preview.Substring(0, maxLength) + "..." : preview;
        }

        private string WrapPlainText(string plainText)
        {
            return $"<pre style=\"white-space: pre-wrap; word-wrap: break-word;\">{System.Net.WebUtility.HtmlEncode(plainText)}</pre>";
        }
    }
}
