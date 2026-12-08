namespace TR.HW.ResTimeout.Application;

using Microsoft.Extensions.DependencyInjection;
using TR.HW.ResTimeout.Application.Common.Messaging;
using TR.HW.ResTimeout.Application.Features.ProcessTimeout;

public static class DependencyInjection
{
    public static IServiceCollection AddResTimeoutApplication(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<ProcessReservationTimeoutCommand, ProcessReservationTimeoutResult>, ProcessReservationTimeoutCommandHandler>();
        return services;
    }
}
