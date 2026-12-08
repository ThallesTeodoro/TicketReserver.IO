namespace TR.HW.ResTimeout.UnitTests.Configuration;

using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TR.HW.ResTimeout.Application;
using TR.HW.ResTimeout.Application.Common.Messaging;
using TR.HW.ResTimeout.Application.Features.ProcessTimeout;
using TR.HW.ResTimeout.Infrastructure;
using TR.HW.ResTimeout.Infrastructure.Configuration;
using TR.HW.ResTimeout.Worker;
using TR.HW.ResTimeout.Worker.Configuration;

public class ConfigurationOptionsTests
{
    [Fact]
    public void KafkaConsumerOptions_ShouldHaveSensibleDefaults()
    {
        // Arrange & Act
        var options = new KafkaConsumerOptions();

        // Assert
        options.Topic.Should().Be("reservation.v1.hold_created.delayed");
        options.GroupId.Should().Be("cg-reservation-timeout");
        options.DeadLetterQueueTopic.Should().Be("reservation.v1.hold_created.delayed.DLQ");
        options.AutoOffsetReset.Should().Be("Earliest");
        options.EnableAutoCommit.Should().BeFalse();
        options.MaxPollIntervalMs.Should().Be(300000);
        options.SessionTimeoutMs.Should().Be(45000);
    }

    [Fact]
    public void DatabaseOptions_ShouldHaveSensibleDefaults()
    {
        // Arrange & Act
        var options = new DatabaseOptions();

        // Assert
        options.CommandTimeoutSeconds.Should().Be(30);
        options.ConnectionString.Should().BeEmpty();
    }

    [Fact]
    public void RedisOptions_ShouldHaveSensibleDefaults()
    {
        // Arrange & Act
        var options = new RedisOptions();

        // Assert
        options.DefaultDatabase.Should().Be(0);
        options.ConnectTimeout.Should().Be(5000);
        options.SyncTimeout.Should().Be(5000);
        options.ConnectionString.Should().BeEmpty();
    }

    [Fact]
    public void AddResTimeoutInfrastructure_WhenDbConnectionStringMissing_ShouldThrowArgumentNullException()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Kafka:BootstrapServers"] = "localhost:9092",
                ["ConnectionStrings:Redis"] = "localhost:6379"
            })
            .Build();
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddResTimeoutInfrastructure(configuration);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("dbConnectionString");
    }

    [Fact]
    public void AddResTimeoutWorker_WhenKafkaBootstrapServersMissing_ShouldThrowArgumentNullException()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ReservationDb"] = "Host=localhost;Database=res",
                ["ConnectionStrings:Redis"] = "localhost:6379"
            })
            .Build();
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddResTimeoutWorker(configuration);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("kafkaBootstrapServers");
    }

    [Fact]
    public void AddResTimeoutInfrastructure_WhenRedisConnectionStringMissing_ShouldThrowArgumentNullException()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ReservationDb"] = "Host=localhost;Database=res",
                ["Kafka:BootstrapServers"] = "localhost:9092"
            })
            .Build();
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddResTimeoutInfrastructure(configuration);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("redisConnectionString");
    }

    [Fact]
    public void AddResTimeoutApplication_ShouldRegisterCommandHandler()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddResTimeoutApplication();

        // Assert
        services.Should().Contain(sd =>
            sd.ServiceType == typeof(ICommandHandler<ProcessReservationTimeoutCommand, ProcessReservationTimeoutResult>) &&
            sd.ImplementationType == typeof(ProcessReservationTimeoutCommandHandler));
    }
}
