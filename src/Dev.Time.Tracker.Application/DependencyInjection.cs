using Dev.Time.Tracker.Application.Ingestion;
using Microsoft.Extensions.DependencyInjection;

namespace Dev.Time.Tracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssemblyContaining(typeof(DependencyInjection));
        });
        services.AddSingleton<IInboundEventParser, InboundEventParser>();
        services.AddSingleton<IHoursXpCalculator, HoursXpCalculator>();
        services.AddSingleton<IMentorshipXpPolicy, CooperativeMentorshipXpPolicy>();
        services.AddSingleton<IIssueTrackerPort, NullIssueTrackerPort>();
        services.AddSingleton<IGitHostPort, NullGitHostPort>();
        services.AddSingleton<IQualityGatePort, NullQualityGatePort>();
        return services;
    }
}
