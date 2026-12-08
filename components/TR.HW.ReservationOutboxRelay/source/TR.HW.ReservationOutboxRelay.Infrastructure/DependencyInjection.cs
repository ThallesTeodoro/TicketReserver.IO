namespace TR.HW.ReservationOutboxRelay.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TR.HW.ReservationOutboxRelay.Application.Interfaces;
using TR.HW.ReservationOutboxRelay.Infrastructure.Configuration;
using TR.HW.ReservationOutboxRelay.Infrastructure.Messaging;
using TR.HW.ReservationOutboxRelay.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddOutboxRelayInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ReservationDb")
            ?? configuration.GetSection($"{OutboxRelayOptions.SectionName}:ConnectionString").Value;

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentNullException(
                nameof(connectionString),
                "A connection string para o banco de reservas ('ConnectionStrings:ReservationDb' ou 'OutboxRelay:ConnectionString') não foi fornecida.");
        }

        var kafkaBootstrapServers = configuration.GetSection($"{KafkaProducerOptions.SectionName}:BootstrapServers").Value;
        if (string.IsNullOrWhiteSpace(kafkaBootstrapServers))
        {
            throw new ArgumentNullException(
                nameof(kafkaBootstrapServers),
                "O endereço do broker Kafka ('Kafka:BootstrapServers') não foi fornecido.");
        }

        services.Configure<OutboxRelayOptions>(options =>
        {
            configuration.GetSection(OutboxRelayOptions.SectionName).Bind(options);
            options.ConnectionString = connectionString;
        });

        services.Configure<KafkaProducerOptions>(configuration.GetSection(KafkaProducerOptions.SectionName));

        services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddSingleton<IKafkaProducer, KafkaProducer>();

        return services;
    }
}
