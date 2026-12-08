namespace TR.HW.ResTimeout.Domain.Entities;

public sealed record ReservationSeatItem(
    Guid SeatId,
    string? SeatLabel);
