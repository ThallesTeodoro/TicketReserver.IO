namespace TR.HW.ReservationOutboxRelay.UnitTests.Application;

using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;
using TR.HW.ReservationOutboxRelay.Application.Interfaces;
using TR.HW.ReservationOutboxRelay.Domain.Entities;

public class DispatchOutboxBatchCommandHandlerTests
{
    private readonly Mock<IOutboxRepository> _outboxRepositoryMock = new();
    private readonly Mock<IKafkaProducer> _kafkaProducerMock = new();
    private readonly Mock<ILogger<DispatchOutboxBatchCommandHandler>> _loggerMock = new();

    private DispatchOutboxBatchCommandHandler CreateSut() =>
        new(_outboxRepositoryMock.Object, _kafkaProducerMock.Object, _loggerMock.Object);

    [Fact]
    public async Task HandleAsync_WhenNoPendingMessages_ShouldReturnZeroResult()
    {
        // Arrange
        _outboxRepositoryMock
            .Setup(r => r.GetPendingBatchAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(new DispatchOutboxBatchCommand(50, 5, 2));

        // Assert
        result.TotalFetched.Should().Be(0);
        result.PublishedCount.Should().Be(0);
        _kafkaProducerMock.Verify(k => k.ProduceAsync(It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenMessageSucceeds_ShouldProduceAndMarkPublished()
    {
        // Arrange
        var message = CreateMessage();
        _outboxRepositoryMock
            .Setup(r => r.GetPendingBatchAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([message]);
        _kafkaProducerMock
            .Setup(k => k.ResolveTopic("reservation.checkout_req"))
            .Returns("reservation.v1.checkout_req");
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(new DispatchOutboxBatchCommand(50, 5, 2));

        // Assert
        result.TotalFetched.Should().Be(1);
        result.PublishedCount.Should().Be(1);
        result.DispatchedTopics.Should().ContainSingle().Which.Should().Be("reservation.v1.checkout_req");
        _kafkaProducerMock.Verify(k => k.ProduceAsync(message, It.IsAny<CancellationToken>()), Times.Once);
        _outboxRepositoryMock.Verify(r => r.MarkAsPublishedAsync(message.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenProduceFailsAndRetriesRemain_ShouldIncrementRetry()
    {
        // Arrange
        var message = CreateMessage(retryCount: 1);
        _outboxRepositoryMock
            .Setup(r => r.GetPendingBatchAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([message]);
        _kafkaProducerMock
            .Setup(k => k.ProduceAsync(message, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Falha de rede com o Kafka"));
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(new DispatchOutboxBatchCommand(50, 5, 2));

        // Assert
        result.RetriedCount.Should().Be(1);
        _outboxRepositoryMock.Verify(r => r.IncrementRetryAsync(
            message.Id,
            "Falha de rede com o Kafka",
            4,
            It.IsAny<CancellationToken>()), Times.Once);
        _outboxRepositoryMock.Verify(r => r.MarkAsFailedAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenMaxRetriesExceeded_ShouldSendToDlqAndMarkAsFailed()
    {
        // Arrange
        var message = CreateMessage(retryCount: 4);
        _outboxRepositoryMock
            .Setup(r => r.GetPendingBatchAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([message]);
        _kafkaProducerMock
            .Setup(k => k.ProduceAsync(message, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Falha permanente de conexão"));
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(new DispatchOutboxBatchCommand(50, 5, 2));

        // Assert
        result.DeadLetteredCount.Should().Be(1);
        _kafkaProducerMock.Verify(k => k.ProduceToDeadLetterQueueAsync(
            message,
            "Falha permanente de conexão",
            It.IsAny<CancellationToken>()), Times.Once);
        _outboxRepositoryMock.Verify(r => r.MarkAsFailedAsync(
            message.Id,
            "Falha permanente de conexão",
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenMaxRetriesExceededAndDlqFails_ShouldStillMarkAsFailed()
    {
        // Arrange
        var message = CreateMessage(retryCount: 4);
        _outboxRepositoryMock
            .Setup(r => r.GetPendingBatchAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([message]);
        _kafkaProducerMock
            .Setup(k => k.ProduceAsync(message, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Broker down"));
        _kafkaProducerMock
            .Setup(k => k.ProduceToDeadLetterQueueAsync(message, "Broker down", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("DLQ also down"));
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(new DispatchOutboxBatchCommand(50, 5, 2));

        // Assert
        result.DeadLetteredCount.Should().Be(1);
        _outboxRepositoryMock.Verify(r => r.MarkAsFailedAsync(
            message.Id,
            "Broker down",
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static OutboxMessage CreateMessage(int retryCount = 0) =>
        OutboxMessage.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "reservation.checkout_req",
            "Reservation",
            Guid.NewGuid(),
            "{\"amount\":100}",
            0,
            DateTime.UtcNow,
            0,
            retryCount,
            null,
            null,
            DateTime.UtcNow);
}
