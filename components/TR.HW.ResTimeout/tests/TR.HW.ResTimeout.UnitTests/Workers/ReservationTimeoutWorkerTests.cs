namespace TR.HW.ResTimeout.UnitTests.Workers;

using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TR.HW.ResTimeout.Application.Common.Messaging;
using TR.HW.ResTimeout.Application.Features.ProcessTimeout;
using TR.HW.ResTimeout.Worker.Configuration;
using TR.HW.ResTimeout.Worker.Messaging;
using TR.HW.ResTimeout.Worker.Workers;

public class ReservationTimeoutWorkerTests
{
    private readonly Mock<IServiceScopeFactory> _scopeFactoryMock = new();
    private readonly Mock<IServiceScope> _scopeMock = new();
    private readonly Mock<IServiceProvider> _serviceProviderMock = new();
    private readonly Mock<ICommandHandler<ProcessReservationTimeoutCommand, ProcessReservationTimeoutResult>> _handlerMock = new();
    private readonly Mock<IKafkaConsumer> _kafkaConsumerMock = new();
    private readonly Mock<ILogger<ReservationTimeoutWorker>> _loggerMock = new();
    private readonly KafkaConsumerOptions _options = new()
    {
        Topic = "reservation.v1.hold_created.delayed",
        GroupId = "cg-reservation-timeout"
    };
    private readonly ReservationTimeoutWorker _sut;

    public ReservationTimeoutWorkerTests()
    {
        _scopeFactoryMock.Setup(s => s.CreateScope()).Returns(_scopeMock.Object);
        _scopeMock.Setup(s => s.ServiceProvider).Returns(_serviceProviderMock.Object);
        _serviceProviderMock.Setup(p => p.GetService(typeof(ICommandHandler<ProcessReservationTimeoutCommand, ProcessReservationTimeoutResult>)))
            .Returns(_handlerMock.Object);

        _sut = new ReservationTimeoutWorker(
            _scopeFactoryMock.Object,
            _kafkaConsumerMock.Object,
            Options.Create(_options),
            _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessMessageAsync_WhenValidMessage_ShouldDispatchCommandToHandler()
    {
        // Arrange
        var reservationId = Guid.NewGuid();
        var messageId = "msg-123";
        var payload = JsonSerializer.Serialize(new
        {
            id = messageId,
            aggregateId = reservationId,
            eventType = "reservation.hold_created"
        });

        var consumeResult = new ConsumeResult<string, string>
        {
            Topic = _options.Topic,
            Partition = 0,
            Offset = 100,
            Message = new Message<string, string>
            {
                Key = reservationId.ToString(),
                Value = payload,
                Headers = new Headers
                {
                    { "correlation_id", Encoding.UTF8.GetBytes(messageId) }
                }
            }
        };

        _handlerMock
            .Setup(h => h.HandleAsync(
                It.Is<ProcessReservationTimeoutCommand>(c =>
                    c.ReservationId == reservationId &&
                    c.MessageId == messageId &&
                    c.ConsumerGroup == _options.GroupId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessReservationTimeoutResult(TimeoutProcessingOutcome.Expired, 1));

        // Act
        await _sut.ProcessMessageAsync(consumeResult, CancellationToken.None);

        // Assert
        _handlerMock.Verify(h => h.HandleAsync(
            It.Is<ProcessReservationTimeoutCommand>(c =>
                c.ReservationId == reservationId &&
                c.MessageId == messageId &&
                c.ConsumerGroup == _options.GroupId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessMessageAsync_WhenInvalidJson_ShouldSendToDlqAndNotInvokeHandler()
    {
        // Arrange
        var consumeResult = new ConsumeResult<string, string>
        {
            Topic = _options.Topic,
            Partition = 0,
            Offset = 105,
            Message = new Message<string, string>
            {
                Key = "invalid-key",
                Value = "NOT_A_VALID_JSON"
            }
        };

        // Act
        await _sut.ProcessMessageAsync(consumeResult, CancellationToken.None);

        // Assert
        _kafkaConsumerMock.Verify(k => k.SendToDlqAsync(
            "invalid-key",
            "NOT_A_VALID_JSON",
            It.Is<string>(reason => reason.Contains("Deserialization error")),
            It.IsAny<Headers>(),
            It.IsAny<CancellationToken>()), Times.Once);

        _handlerMock.Verify(h => h.HandleAsync(It.IsAny<ProcessReservationTimeoutCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessMessageAsync_WhenTraceparentPresent_ShouldProcessWithoutError()
    {
        // Arrange
        var reservationId = Guid.NewGuid();
        var messageId = "msg-trace";
        var traceparent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        var payload = JsonSerializer.Serialize(new
        {
            id = messageId,
            aggregateId = reservationId
        });

        var consumeResult = new ConsumeResult<string, string>
        {
            Topic = _options.Topic,
            Partition = 0,
            Offset = 106,
            Message = new Message<string, string>
            {
                Key = reservationId.ToString(),
                Value = payload,
                Headers = new Headers
                {
                    { "traceparent", Encoding.UTF8.GetBytes(traceparent) }
                }
            }
        };

        _handlerMock
            .Setup(h => h.HandleAsync(It.IsAny<ProcessReservationTimeoutCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessReservationTimeoutResult(TimeoutProcessingOutcome.AlreadyProcessed));

        // Act
        await _sut.ProcessMessageAsync(consumeResult, CancellationToken.None);

        // Assert
        _handlerMock.Verify(h => h.HandleAsync(
            It.Is<ProcessReservationTimeoutCommand>(c => c.ReservationId == reservationId && c.MessageId == messageId),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
