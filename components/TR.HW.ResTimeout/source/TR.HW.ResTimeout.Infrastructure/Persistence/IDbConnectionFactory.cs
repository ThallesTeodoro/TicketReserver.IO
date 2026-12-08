namespace TR.HW.ResTimeout.Infrastructure.Persistence;

using System.Data.Common;

public interface IDbConnectionFactory
{
    Task<DbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default);
}
