using HorasExperiencia.Application.Common.Interfaces;
using HorasExperiencia.Infrastructure.Feriados;
using Microsoft.Extensions.DependencyInjection;

namespace HorasExperiencia.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddHttpClient("NagerDate", client =>
        {
            client.BaseAddress = new Uri("https://date.nager.at/api/v3/");
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("HorasExperiencia/1.0");
        });

        services.AddSingleton<ICatalogoFeriados, CatalogoFeriados>();
        return services;
    }
}
