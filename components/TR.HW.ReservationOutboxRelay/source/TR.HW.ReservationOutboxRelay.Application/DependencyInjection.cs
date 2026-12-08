namespace TR.HW.ReservationOutboxRelay.Application;

using Microsoft.Extensions.DependencyInjection;
using TR.HW.ReservationOutboxRelay.Application.Common.Messaging;
using TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;

public static class DependencyInjection
{
    public static IServiceCollection AddOutboxRelayApplication(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<DispatchOutboxBatchCommand, DispatchOutboxBatchResult>, DispatchOutboxBatchCommandHandler>();
        return services;
    }
}
