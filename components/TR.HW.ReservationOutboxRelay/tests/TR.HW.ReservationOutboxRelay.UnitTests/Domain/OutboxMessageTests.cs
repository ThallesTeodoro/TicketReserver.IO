namespace TR.HW.ReservationOutboxRelay.UnitTests.Domain;

using FluentAssertions;
using TR.HW.ReservationOutboxRelay.Domain.Entities;
using TR.HW.ReservationOutboxRelay.Domain.Enums;
using TR.HW.ReservationOutboxRelay.Domain.Exceptions;

public class OutboxMessageTests
{
    [Fact]
    public void Rehydrate_WhenValid_ShouldPopulateAllProperties()
    {
        // Arrange
        var id = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var aggregateId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        // Act
        var message = OutboxMessage.Rehydrate(
            id,
            correlationId,
            "reservation.checkout_req",
            "Reservation",
            aggregateId,
            "{\"amount\":100}",
            0,
            now,
            (int)OutboxMessageStatus.Pending,
            0,
            null,
            null,
            now);

        // Assert
        message.Id.Should().Be(id);
        message.CorrelationId.Should().Be(correlationId);
        message.EventType.Should().Be("reservation.checkout_req");
        message.AggregateType.Should().Be("Reservation");
        message.AggregateId.Should().Be(aggregateId);
        message.Status.Should().Be(OutboxMessageStatus.Pending);
        message.RetryCount.Should().Be(0);
        message.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void Rehydrate_WhenIdIsEmpty_ShouldThrowDomainException()
    {
        // Arrange
        var act = () => OutboxMessage.Rehydrate(
            Guid.Empty,
            Guid.NewGuid(),
            "reservation.checkout_req",
            "Reservation",
            Guid.NewGuid(),
            "{}",
            0,
            DateTime.UtcNow,
            0,
            0,
            null,
            null,
            DateTime.UtcNow);

        // Act & Assert
        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rehydrate_WhenEventTypeIsEmpty_ShouldThrowDomainException(string eventType)
    {
        // Arrange
        var act = () => OutboxMessage.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            eventType,
            "Reservation",
            Guid.NewGuid(),
            "{}",
            0,
            DateTime.UtcNow,
            0,
            0,
            null,
            null,
            DateTime.UtcNow);

        // Act & Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Rehydrate_WhenAggregateIdIsEmpty_ShouldThrowDomainException()
    {
        // Arrange
        var act = () => OutboxMessage.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "reservation.checkout_req",
            "Reservation",
            Guid.Empty,
            "{}",
            0,
            DateTime.UtcNow,
            99,
            -1,
            null,
            null,
            DateTime.UtcNow);

        // Act & Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MarkAsPublished_ShouldTransitionStatusAndClearError()
    {
        // Arrange
        var message = CreateMessage(retryCount: 1, errorMessage: "previous error");
        var processedAt = DateTime.UtcNow;

        // Act
        message.MarkAsPublished(processedAt);

        // Assert
        message.Status.Should().Be(OutboxMessageStatus.Published);
        message.ProcessedAt.Should().Be(processedAt);
        message.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void RegisterTransientFailure_ShouldIncrementRetryAndScheduleDeliverAfter()
    {
        // Arrange
        var message = CreateMessage(retryCount: 1);
        var now = DateTime.UtcNow;

        // Act
        var nextDelay = message.CalculateNextDelaySeconds(2);
        message.RegisterTransientFailure("Kafka timeout", nextDelay, now);

        // Assert
        nextDelay.Should().Be(4);
        message.RetryCount.Should().Be(2);
        message.Status.Should().Be(OutboxMessageStatus.Pending);
        message.ErrorMessage.Should().Be("Kafka timeout");
        message.DeliverAfter.Should().Be(now.AddSeconds(4));
    }

    [Fact]
    public void MarkAsFailed_WhenMaxRetriesReached_ShouldTransitionToFailed()
    {
        // Arrange
        var message = CreateMessage(retryCount: 4);
        var failedAt = DateTime.UtcNow;

        // Act
        var shouldDlq = message.ShouldDeadLetter(5);
        message.MarkAsFailed("Fatal broker error", failedAt);

        // Assert
        shouldDlq.Should().BeTrue();
        message.Status.Should().Be(OutboxMessageStatus.Failed);
        message.ErrorMessage.Should().Be("Fatal broker error");
        message.ProcessedAt.Should().Be(failedAt);
    }

    private static OutboxMessage CreateMessage(int retryCount = 0, string? errorMessage = null)
    {
        return OutboxMessage.Rehydrate(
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
            errorMessage,
            null,
            DateTime.UtcNow);
    }
}
