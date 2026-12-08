namespace TR.HW.ResTimeout.UnitTests.Application;

using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TR.HW.ResTimeout.Application.Features.ProcessTimeout;
using TR.HW.ResTimeout.Application.Interfaces;
using TR.HW.ResTimeout.Domain.Entities;

public class ProcessReservationTimeoutCommandHandlerTests
{
    private readonly Mock<IReservationTimeoutRepository> _repositoryMock = new();
    private readonly Mock<ISeatLockManager> _seatLockManagerMock = new();
    private readonly Mock<ILogger<ProcessReservationTimeoutCommandHandler>> _loggerMock = new();

    private ProcessReservationTimeoutCommandHandler CreateSut() =>
        new(_repositoryMock.Object, _seatLockManagerMock.Object, _loggerMock.Object);

    [Fact]
    public async Task HandleAsync_WhenAlreadyInInbox_ShouldSkipProcessing()
    {
        // Arrange
        var command = new ProcessReservationTimeoutCommand(Guid.NewGuid(), "msg-dup", "cg-reservation-timeout");
        _repositoryMock
            .Setup(r => r.IsMessageProcessedAsync(command.MessageId, command.ConsumerGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(command);

        // Assert
        result.Outcome.Should().Be(TimeoutProcessingOutcome.AlreadyProcessed);
        _repositoryMock.Verify(r => r.GetReservationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _repositoryMock.Verify(r => r.ExpireReservationAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenReservationNotFound_ShouldRecordInboxAndReturnNotFound()
    {
        // Arrange
        var command = new ProcessReservationTimeoutCommand(Guid.NewGuid(), "msg-notfound", "cg-reservation-timeout");
        _repositoryMock
            .Setup(r => r.IsMessageProcessedAsync(command.MessageId, command.ConsumerGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repositoryMock
            .Setup(r => r.GetReservationAsync(command.ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReservationTimeout?)null);
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(command);

        // Assert
        result.Outcome.Should().Be(TimeoutProcessingOutcome.ReservationNotFound);
        _repositoryMock.Verify(r => r.RecordProcessedMessageAsync(command.MessageId, command.ConsumerGroup, command.EventType, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.ExpireReservationAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenAwaitingPayment_ShouldExpireAndReleaseSeatLocks()
    {
        // Arrange
        var reservationId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var command = new ProcessReservationTimeoutCommand(reservationId, "msg-123", "cg-reservation-timeout");

        var reservation = ReservationTimeout.Rehydrate(
            reservationId,
            "AWAITING_PAYMENT",
            eventId,
            Guid.NewGuid(),
            [new ReservationSeatItem(seatId, "A-1")]);

        _repositoryMock.Setup(r => r.IsMessageProcessedAsync(command.MessageId, command.ConsumerGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repositoryMock.Setup(r => r.GetReservationAsync(reservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservation);
        _repositoryMock.Setup(r => r.ExpireReservationAsync(reservationId, command.MessageId, command.ConsumerGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _seatLockManagerMock.Setup(s => s.ReleaseSeatLocksAsync(eventId, It.Is<IEnumerable<Guid>>(ids => ids.Contains(seatId)), reservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(command);

        // Assert
        result.Outcome.Should().Be(TimeoutProcessingOutcome.Expired);
        result.ReleasedSeatsCount.Should().Be(1);
        _repositoryMock.Verify(r => r.ExpireReservationAsync(reservationId, command.MessageId, command.ConsumerGroup, It.IsAny<CancellationToken>()), Times.Once);
        _seatLockManagerMock.Verify(s => s.ReleaseSeatLocksAsync(eventId, It.Is<IEnumerable<Guid>>(ids => ids.Contains(seatId)), reservationId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("PROCESSING_PAYMENT")]
    [InlineData("CONFIRMED")]
    public async Task HandleAsync_WhenStatusNotExpirable_ShouldSkipAndRecordInbox(string status)
    {
        // Arrange
        var reservationId = Guid.NewGuid();
        var command = new ProcessReservationTimeoutCommand(reservationId, "msg-skip", "cg-reservation-timeout");
        var reservation = ReservationTimeout.Rehydrate(
            reservationId,
            status,
            Guid.NewGuid(),
            Guid.NewGuid(),
            [new ReservationSeatItem(Guid.NewGuid(), "A-1")]);

        _repositoryMock.Setup(r => r.IsMessageProcessedAsync(command.MessageId, command.ConsumerGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repositoryMock.Setup(r => r.GetReservationAsync(reservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservation);
        var sut = CreateSut();

        // Act
        var result = await sut.HandleAsync(command);

        // Assert
        result.Outcome.Should().Be(TimeoutProcessingOutcome.SkippedNonExpirableStatus);
        _repositoryMock.Verify(r => r.ExpireReservationAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _seatLockManagerMock.Verify(s => s.ReleaseSeatLocksAsync(It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _repositoryMock.Verify(r => r.RecordProcessedMessageAsync(command.MessageId, command.ConsumerGroup, command.EventType, It.IsAny<CancellationToken>()), Times.Once);
    }
}
