using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using ZenQueue.Infrastructure;
using ZenQueue.Infrastructure.Data;

namespace ZenQueue.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();

		// Register infrastructure services
		builder.Services.AddInfrastructureServices(builder.Configuration);

		// Initialize database on app startup for desktop
		var app = builder.Build();
		InitializeDatabase(app.Services);
		
		// Start email sync in background (non-blocking)
		_ = SyncEmailsAsync(app.Services);

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return app;
	}

	private static void InitializeDatabase(IServiceProvider services)
	{
		try
		{
			using (var scope = services.CreateScope())
			{
				var db = scope.ServiceProvider.GetRequiredService<ZenQueueDbContext>();
				db.Database.EnsureCreated();

				// Seed sample data if empty
				if (!db.Emails.Any())
				{
					var e1 = new ZenQueue.Shared.Domain.Email
					{
						ExternalId = "ext-1",
						AccountId = "user@example.com",
						Sender = "alice@example.com",
						Recipients = "user@example.com",
						Subject = "Schedule meeting about Q1 roadmap",
						BodyPreview = "Can we schedule time to discuss the Q1 roadmap?",
						BodyHtml = "<p>Can we schedule time to discuss the Q1 roadmap?</p>",
						ReceivedAt = DateTimeOffset.UtcNow.AddHours(-3)
					};

					var e2 = new ZenQueue.Shared.Domain.Email
					{
						ExternalId = "ext-2",
						AccountId = "user@example.com",
						Sender = "bob@example.com",
						Recipients = "user@example.com",
						Subject = "Please review the attached doc",
						BodyPreview = "Please review the draft and let me know.",
						BodyHtml = "<p>Please review the draft and let me know.</p>",
						ReceivedAt = DateTimeOffset.UtcNow.AddDays(-1)
					};

					db.Emails.Add(e1);
					db.Emails.Add(e2);
					db.TriageItems.Add(new ZenQueue.Shared.Domain.TriageItem { EmailId = e1.Id, IsTriaged = false });
					db.TriageItems.Add(new ZenQueue.Shared.Domain.TriageItem { EmailId = e2.Id, IsTriaged = false });
					db.SaveChanges();
				}
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex}");
		}
	}

	private static async Task SyncEmailsAsync(IServiceProvider services)
	{
		try
		{
			// Wait a moment for app to fully initialize
			await Task.Delay(2000);
			
			using (var scope = services.CreateScope())
			{
				var emailService = scope.ServiceProvider.GetService<ZenQueue.Shared.Services.IEmailService>();
				if (emailService != null)
				{
					System.Diagnostics.Debug.WriteLine("Starting background email sync...");
					await emailService.SyncAsync(CancellationToken.None);
					System.Diagnostics.Debug.WriteLine("Email sync completed");
				}
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Email sync error: {ex}");
			// Don't crash app on email sync failure
		}
	}
}
