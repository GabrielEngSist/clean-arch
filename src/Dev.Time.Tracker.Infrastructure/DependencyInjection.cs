using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Infrastructure.Holidays;
using Dev.Time.Tracker.Infrastructure.Shares;
using Microsoft.Extensions.DependencyInjection;

namespace Dev.Time.Tracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddHttpClient("NagerDate", client =>
        {
            client.BaseAddress = new Uri("https://date.nager.at/api/v3/");
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Dev.Time.Tracker/1.0");
        });

        services.AddSingleton<IHolidayCatalog, HolidayCatalog>();
        services.AddSingleton<IShareStore, FileShareStore>();
        return services;
    }
}
