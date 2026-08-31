using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Infrastructure.Auth;
using Dev.Time.Tracker.Infrastructure.Holidays;
using Dev.Time.Tracker.Infrastructure.Persistence;
using Dev.Time.Tracker.Infrastructure.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dev.Time.Tracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient("NagerDate", client =>
        {
            client.BaseAddress = new Uri("https://date.nager.at/api/v3/");
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Dev.Time.Tracker/1.0");
        });

        services.AddSingleton<IHolidayCatalog, HolidayCatalog>();
        services.AddSingleton<IShareStore, FileShareStore>();
        services.AddScoped<IWebhookAuthenticator, HmacWebhookAuthenticator>();
        services.AddSingleton(_ => new SessionSigner(configuration["Auth:SigningKey"] ?? "dev-time-tracker-dev-key"));

        var connection = configuration["DATABASE_URL"]
                         ?? configuration.GetConnectionString("Tracker");
        var forceMemory = (configuration["Database:Provider"] ?? "").Equals("InMemory", StringComparison.OrdinalIgnoreCase)
                           && string.IsNullOrWhiteSpace(configuration["DATABASE_URL"]);
        var useNeon = !forceMemory && !string.IsNullOrWhiteSpace(connection);

        if (useNeon)
        {
            var schemaConnection = ToNpgsqlConnectionString(configuration["DATABASE_URL_UNPOOLED"] ?? connection!);
            services.AddDbContext<TrackerDbContext>(options => options.UseNpgsql(schemaConnection));
            services.AddScoped<IHeroStore, EfHeroStore>();
            services.AddScoped<IWorldStore, EfWorldStore>();
            services.AddScoped<IQuestStore, EfQuestStore>();
            services.AddScoped<IXpLedger, EfXpLedger>();
            services.AddScoped<IInventoryStore, EfInventoryStore>();
            services.AddScoped<IProgressionCatalog, EfProgressionCatalog>();
            services.AddScoped<IWebhookCredentialStore, EfWebhookCredentialStore>();
            services.AddScoped<IIntegrationStore, EfIntegrationStore>();
            services.AddScoped<ICommunityStore, EfCommunityStore>();
            services.AddHostedService<DatabaseInitializer>();
        }
        else
        {
            services.AddSingleton(sp =>
            {
                var store = new InMemoryRpgStore();
                var secret = configuration["Webhooks:DefaultSecret"];
                if (!string.IsNullOrWhiteSpace(secret))
                {
                    store.SeedWebhook("custom", secret);
                }

                return store;
            });
            services.AddSingleton<IHeroStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IWorldStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IQuestStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IXpLedger>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IInventoryStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IProgressionCatalog>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IWebhookCredentialStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<IIntegrationStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
            services.AddSingleton<ICommunityStore>(sp => sp.GetRequiredService<InMemoryRpgStore>());
        }

        return services;
    }

    internal static string ToNpgsqlConnectionString(string value)
    {
        if (!value.StartsWith("postgres", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var uri = new Uri(value.Replace("postgresql://", "http://", StringComparison.OrdinalIgnoreCase)
            .Replace("postgres://", "http://", StringComparison.OrdinalIgnoreCase));
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
            Database = uri.AbsolutePath.Trim('/'),
            SslMode = Npgsql.SslMode.Require
        };
        return builder.ConnectionString;
    }
}
