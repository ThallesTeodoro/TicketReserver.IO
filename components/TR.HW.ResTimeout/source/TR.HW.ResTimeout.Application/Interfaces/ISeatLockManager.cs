namespace TR.HW.ResTimeout.Application.Interfaces;

public interface ISeatLockManager
{
    Task<int> ReleaseSeatLocksAsync(Guid eventId, IEnumerable<Guid> seatIds, Guid reservationId, CancellationToken ct = default);
}
