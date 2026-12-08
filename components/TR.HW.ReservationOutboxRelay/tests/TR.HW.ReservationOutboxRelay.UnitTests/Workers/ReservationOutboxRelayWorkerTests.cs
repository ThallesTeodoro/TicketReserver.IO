namespace TR.HW.ReservationOutboxRelay.UnitTests.Workers;

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TR.HW.ReservationOutboxRelay.Application.Common.Messaging;
using TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;
using TR.HW.ReservationOutboxRelay.Infrastructure.Configuration;
using TR.HW.ReservationOutboxRelay.Worker.Workers;

public class ReservationOutboxRelayWorkerTests
{
    private readonly Mock<IServiceScopeFactory> _scopeFactoryMock = new();
    private readonly Mock<IServiceScope> _scopeMock = new();
    private readonly Mock<IServiceProvider> _serviceProviderMock = new();
    private readonly Mock<ICommandHandler<DispatchOutboxBatchCommand, DispatchOutboxBatchResult>> _handlerMock = new();
    private readonly Mock<ILogger<ReservationOutboxRelayWorker>> _loggerMock = new();

    private readonly OutboxRelayOptions _options = new()
    {
        BatchSize = 10,
        IntervalMilliseconds = 100,
        EmptyDelayMilliseconds = 200,
        MaxRetries = 5,
        RetryBaseDelaySeconds = 2
    };

    public ReservationOutboxRelayWorkerTests()
    {
        _scopeFactoryMock.Setup(s => s.CreateScope()).Returns(_scopeMock.Object);
        _scopeMock.Setup(s => s.ServiceProvider).Returns(_serviceProviderMock.Object);
        _serviceProviderMock.Setup(p => p.GetService(typeof(ICommandHandler<DispatchOutboxBatchCommand, DispatchOutboxBatchResult>)))
            .Returns(_handlerMock.Object);
    }

    private ReservationOutboxRelayWorker CreateSut()
    {
        var optionsMock = new Mock<IOptions<OutboxRelayOptions>>();
        optionsMock.Setup(o => o.Value).Returns(_options);

        return new ReservationOutboxRelayWorker(
            _scopeFactoryMock.Object,
            optionsMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenNoMessages_ShouldReturnZero()
    {
        // Arrange
        _handlerMock
            .Setup(h => h.HandleAsync(
                It.Is<DispatchOutboxBatchCommand>(c => c.BatchSize == _options.BatchSize),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DispatchOutboxBatchResult(0, 0, 0, 0, []));
        var sut = CreateSut();

        // Act
        var result = await sut.ProcessBatchAsync();

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessagesDispatched_ShouldReturnTotalFetched()
    {
        // Arrange
        _handlerMock
            .Setup(h => h.HandleAsync(
                It.Is<DispatchOutboxBatchCommand>(c =>
                    c.BatchSize == _options.BatchSize &&
                    c.MaxRetries == _options.MaxRetries &&
                    c.RetryBaseDelaySeconds == _options.RetryBaseDelaySeconds),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DispatchOutboxBatchResult(2, 2, 0, 0, ["reservation.v1.checkout_req"]));
        var sut = CreateSut();

        // Act
        var result = await sut.ProcessBatchAsync();

        // Assert
        result.Should().Be(2);
    }
}
