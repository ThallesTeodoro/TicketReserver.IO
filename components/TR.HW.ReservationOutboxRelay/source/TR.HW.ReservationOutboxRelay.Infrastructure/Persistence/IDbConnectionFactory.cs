namespace TR.HW.ReservationOutboxRelay.Infrastructure.Persistence;

using System.Data.Common;

public interface IDbConnectionFactory
{
    Task<DbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default);
}
