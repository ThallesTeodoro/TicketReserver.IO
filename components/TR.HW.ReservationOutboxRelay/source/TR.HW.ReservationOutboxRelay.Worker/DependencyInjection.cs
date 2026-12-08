namespace TR.HW.ReservationOutboxRelay.Worker;

using Microsoft.Extensions.DependencyInjection;
using TR.HW.ReservationOutboxRelay.Worker.Workers;

public static class DependencyInjection
{
    public static IServiceCollection AddOutboxRelayWorker(this IServiceCollection services)
    {
        services.AddHostedService<ReservationOutboxRelayWorker>();
        return services;
    }
}
