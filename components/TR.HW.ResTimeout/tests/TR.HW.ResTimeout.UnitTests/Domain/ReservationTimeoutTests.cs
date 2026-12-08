namespace TR.HW.ResTimeout.UnitTests.Domain;

using FluentAssertions;
using TR.HW.ResTimeout.Domain.Entities;
using TR.HW.ResTimeout.Domain.Enums;
using TR.HW.ResTimeout.Domain.Exceptions;

public class ReservationTimeoutTests
{
    [Fact]
    public void Rehydrate_WhenValid_ShouldPopulatePropertiesAndParseStatus()
    {
        // Arrange
        var id = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var seat1 = Guid.NewGuid();

        // Act
        var reservation = ReservationTimeout.Rehydrate(
            id,
            "AWAITING_PAYMENT",
            eventId,
            customerId,
            [new ReservationSeatItem(seat1, "A-1"), new ReservationSeatItem(seat1, "A-1")]);

        // Assert
        reservation.Id.Should().Be(id);
        reservation.EventId.Should().Be(eventId);
        reservation.CustomerId.Should().Be(customerId);
        reservation.Status.Should().Be(ReservationStatus.AwaitingPayment);
        reservation.CanExpire().Should().BeTrue();
        reservation.GetDistinctSeatIds().Should().ContainSingle().Which.Should().Be(seat1);
    }

    [Fact]
    public void Rehydrate_WhenIdEmpty_ShouldThrowDomainException()
    {
        // Arrange
        var act = () => ReservationTimeout.Rehydrate(Guid.Empty, "AWAITING_PAYMENT", Guid.NewGuid(), Guid.NewGuid(), []);

        // Act & Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Rehydrate_WhenEventIdEmpty_ShouldThrowDomainException()
    {
        // Arrange
        var act = () => ReservationTimeout.Rehydrate(Guid.NewGuid(), "AWAITING_PAYMENT", Guid.Empty, Guid.NewGuid(), []);

        // Act & Assert
        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rehydrate_WhenStatusEmpty_ShouldThrowDomainException(string status)
    {
        // Arrange
        var act = () => ReservationTimeout.Rehydrate(Guid.NewGuid(), status, Guid.NewGuid(), Guid.NewGuid(), []);

        // Act & Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MarkAsExpired_WhenAwaitingPayment_ShouldTransitionToExpiredWithTimeoutReason()
    {
        // Arrange
        var reservation = ReservationTimeout.Rehydrate(
            Guid.NewGuid(),
            "AWAITING_PAYMENT",
            Guid.NewGuid(),
            Guid.NewGuid(),
            []);

        // Act
        reservation.MarkAsExpired();

        // Assert
        reservation.Status.Should().Be(ReservationStatus.Expired);
        reservation.RawStatus.Should().Be("EXPIRED");
        reservation.CancellationReason.Should().Be("PAYMENT_TIMEOUT");
    }

    [Theory]
    [InlineData("PROCESSING_PAYMENT")]
    [InlineData("CONFIRMED")]
    [InlineData("CANCELLED")]
    [InlineData("SOMETHING_ELSE")]
    public void MarkAsExpired_WhenNotAwaitingPayment_ShouldThrowDomainException(string status)
    {
        // Arrange
        var reservation = ReservationTimeout.Rehydrate(
            Guid.NewGuid(),
            status,
            Guid.NewGuid(),
            Guid.NewGuid(),
            []);

        // Act
        var act = () => reservation.MarkAsExpired();

        // Assert
        reservation.CanExpire().Should().BeFalse();
        act.Should().Throw<DomainException>();
    }
}
