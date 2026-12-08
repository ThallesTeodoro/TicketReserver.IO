namespace TR.HW.ResTimeout.Domain.Entities;

using TR.HW.ResTimeout.Domain.Enums;
using TR.HW.ResTimeout.Domain.Exceptions;

public sealed class ReservationTimeout
{
    private readonly List<ReservationSeatItem> _items;

    private ReservationTimeout(
        Guid id,
        string rawStatus,
        ReservationStatus status,
        Guid eventId,
        Guid customerId,
        IEnumerable<ReservationSeatItem> items)
    {
        Id = id;
        RawStatus = rawStatus;
        Status = status;
        EventId = eventId;
        CustomerId = customerId;
        _items = [.. items];
    }

    public Guid Id { get; }
    public string RawStatus { get; private set; }
    public ReservationStatus Status { get; private set; }
    public Guid EventId { get; }
    public Guid CustomerId { get; }
    public string? CancellationReason { get; private set; }
    public IReadOnlyCollection<ReservationSeatItem> Items => _items.AsReadOnly();

    public static ReservationTimeout Rehydrate(
        Guid id,
        string status,
        Guid eventId,
        Guid customerId,
        IEnumerable<ReservationSeatItem> items)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("ReservationTimeout Id cannot be empty.");
        }

        if (eventId == Guid.Empty)
        {
            throw new DomainException("ReservationTimeout EventId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(status))
        {
            throw new DomainException("ReservationTimeout Status cannot be empty.");
        }

        return new ReservationTimeout(
            id,
            status,
            ParseStatus(status),
            eventId,
            customerId,
            items ?? []);
    }

    public bool CanExpire() => Status == ReservationStatus.AwaitingPayment;

    public void MarkAsExpired()
    {
        if (!CanExpire())
        {
            throw new DomainException($"Cannot expire reservation '{Id}' in status '{RawStatus}'.");
        }

        Status = ReservationStatus.Expired;
        RawStatus = "EXPIRED";
        CancellationReason = "PAYMENT_TIMEOUT";
    }

    public IReadOnlyList<Guid> GetDistinctSeatIds() =>
        _items.Select(i => i.SeatId).Distinct().ToList().AsReadOnly();

    public static ReservationStatus ParseStatus(string status) => status.Trim().ToUpperInvariant() switch
    {
        "AWAITING_PAYMENT" => ReservationStatus.AwaitingPayment,
        "PROCESSING_PAYMENT" => ReservationStatus.ProcessingPayment,
        "CONFIRMED" => ReservationStatus.Confirmed,
        "EXPIRED" => ReservationStatus.Expired,
        "CANCELLED" => ReservationStatus.Cancelled,
        _ => ReservationStatus.Unknown
    };
}
