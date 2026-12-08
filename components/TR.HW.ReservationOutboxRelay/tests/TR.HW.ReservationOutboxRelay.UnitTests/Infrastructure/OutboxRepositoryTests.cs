namespace TR.HW.ReservationOutboxRelay.UnitTests.Infrastructure;

using FluentAssertions;
using Moq;
using TR.HW.ReservationOutboxRelay.Application.Interfaces;
using TR.HW.ReservationOutboxRelay.Domain.Enums;
using TR.HW.ReservationOutboxRelay.Infrastructure.Persistence;

public class OutboxRepositoryTests
{
    private readonly Mock<IDbConnectionFactory> _connectionFactoryMock = new();
    private readonly OutboxRepository _sut;

    public OutboxRepositoryTests()
    {
        _sut = new OutboxRepository(_connectionFactoryMock.Object);
    }

    [Fact]
    public void OutboxMessageRecord_ToDomain_ShouldMapAllPropertiesCorrectly()
    {
        // Arrange
        var id = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var aggregateId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var record = new OutboxMessageRecord(
            id,
            correlationId,
            "reservation.checkout_req",
            "Reservation",
            aggregateId,
            "{\"amount\":100}",
            0,
            now,
            0,
            0,
            null,
            null,
            now);

        // Act
        var domain = record.ToDomain();

        // Assert
        domain.Id.Should().Be(id);
        domain.CorrelationId.Should().Be(correlationId);
        domain.EventType.Should().Be("reservation.checkout_req");
        domain.AggregateType.Should().Be("Reservation");
        domain.AggregateId.Should().Be(aggregateId);
        domain.Status.Should().Be(OutboxMessageStatus.Pending);
        domain.RetryCount.Should().Be(0);
        domain.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void Repository_ShouldImplementIOutboxRepository()
    {
        // Arrange & Act & Assert
        _sut.Should().BeAssignableTo<IOutboxRepository>();
    }
}
