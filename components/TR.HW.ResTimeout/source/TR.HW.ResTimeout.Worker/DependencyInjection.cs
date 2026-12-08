namespace TR.HW.ResTimeout.Worker;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TR.HW.ResTimeout.Worker.Configuration;
using TR.HW.ResTimeout.Worker.Messaging;
using TR.HW.ResTimeout.Worker.Workers;

public static class DependencyInjection
{
    public static IServiceCollection AddResTimeoutWorker(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var kafkaBootstrapServers = configuration.GetSection($"{KafkaConsumerOptions.SectionName}:BootstrapServers").Value;
        if (string.IsNullOrWhiteSpace(kafkaBootstrapServers))
        {
            throw new ArgumentNullException(
                nameof(kafkaBootstrapServers),
                "O endereço do broker Kafka ('Kafka:BootstrapServers') não foi fornecido.");
        }

        services.Configure<KafkaConsumerOptions>(configuration.GetSection(KafkaConsumerOptions.SectionName));
        services.AddSingleton<IKafkaConsumer, KafkaConsumer>();
        services.AddHostedService<ReservationTimeoutWorker>();

        return services;
    }
}
