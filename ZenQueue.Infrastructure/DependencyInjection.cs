using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ZenQueue.Infrastructure.Data;
using ZenQueue.Infrastructure.Services;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Configure DbContext - default to SQLite file; callers can override
            var conn = configuration.GetConnectionString("ZenQueue") ?? "Data Source=zenqueue.db";
            services.AddDbContext<ZenQueueDbContext>(opt => opt.UseSqlite(conn));

            // Services
            services.AddScoped<IStorageService, EfCoreStorageService>();
            services.AddScoped<IQuadrantService, QuadrantService>();
            services.AddScoped<ITriageService, TriageService>();
            services.AddScoped<IEmailService, MailKitEmailService>();
            services.AddScoped<ILLMAssistService, OllamaLLMAssistService>();
            services.AddScoped<ISettingsService, SettingsService>();
            services.AddScoped<INotificationService, NotificationService>();

            // HttpClient for LLM
            services.AddHttpClient<ILLMAssistService, OllamaLLMAssistService>();

            return services;
        }
    }
}
