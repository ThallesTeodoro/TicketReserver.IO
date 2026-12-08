namespace TR.HW.ReservationOutboxRelay.UnitTests.Infrastructure;

using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TR.HW.ReservationOutboxRelay.Application;
using TR.HW.ReservationOutboxRelay.Application.Common.Messaging;
using TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;
using TR.HW.ReservationOutboxRelay.Infrastructure;
using TR.HW.ReservationOutboxRelay.Infrastructure.Configuration;
using TR.HW.ReservationOutboxRelay.Worker;

public class DependencyInjectionTests
{
    [Fact]
    public void AddOutboxRelayInfrastructure_WhenConnectionStringMissing_ShouldThrowArgumentNullException()
    {
        // Arrange
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "Kafka:BootstrapServers", "localhost:9094" }
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddOutboxRelayInfrastructure(configuration);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddOutboxRelayInfrastructure_WhenKafkaBootstrapServersMissing_ShouldThrowArgumentNullException()
    {
        // Arrange
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "ConnectionStrings:ReservationDb", "Host=localhost;Database=reservation_db" }
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddOutboxRelayInfrastructure(configuration);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddOutboxRelayInfrastructure_WhenConfiguredCorrectly_ShouldBindOptionsAndRegisterLayers()
    {
        // Arrange
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "ConnectionStrings:ReservationDb", "Host=localhost;Database=reservation_db" },
            { "Kafka:BootstrapServers", "localhost:9094" },
            { "Kafka:CheckoutTopic", "custom.checkout" },
            { "OutboxRelay:BatchSize", "100" }
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services
            .AddOutboxRelayApplication()
            .AddOutboxRelayInfrastructure(configuration)
            .AddOutboxRelayWorker();
        var provider = services.BuildServiceProvider();

        // Assert
        var outboxOptions = provider.GetRequiredService<IOptions<OutboxRelayOptions>>().Value;
        var kafkaOptions = provider.GetRequiredService<IOptions<KafkaProducerOptions>>().Value;
        outboxOptions.ConnectionString.Should().Be("Host=localhost;Database=reservation_db");
        outboxOptions.BatchSize.Should().Be(100);
        kafkaOptions.BootstrapServers.Should().Be("localhost:9094");
        kafkaOptions.CheckoutTopic.Should().Be("custom.checkout");

        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetService<ICommandHandler<DispatchOutboxBatchCommand, DispatchOutboxBatchResult>>();
        handler.Should().NotBeNull();
    }
}
