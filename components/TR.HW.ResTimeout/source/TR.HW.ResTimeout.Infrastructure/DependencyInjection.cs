namespace TR.HW.ResTimeout.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using TR.HW.ResTimeout.Application.Interfaces;
using TR.HW.ResTimeout.Infrastructure.Caching;
using TR.HW.ResTimeout.Infrastructure.Configuration;
using TR.HW.ResTimeout.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddResTimeoutInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var dbConnectionString = configuration.GetConnectionString("ReservationDb")
            ?? configuration.GetSection($"{DatabaseOptions.SectionName}:ConnectionString").Value;

        if (string.IsNullOrWhiteSpace(dbConnectionString))
        {
            throw new ArgumentNullException(
                nameof(dbConnectionString),
                "A connection string para o banco de reservas ('ConnectionStrings:ReservationDb' ou 'Database:ConnectionString') não foi fornecida.");
        }

        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? configuration.GetSection($"{RedisOptions.SectionName}:ConnectionString").Value;

        if (string.IsNullOrWhiteSpace(redisConnectionString))
        {
            throw new ArgumentNullException(
                nameof(redisConnectionString),
                "A connection string do Redis ('ConnectionStrings:Redis' ou 'Redis:ConnectionString') não foi fornecida.");
        }

        services.Configure<DatabaseOptions>(options =>
        {
            configuration.GetSection(DatabaseOptions.SectionName).Bind(options);
            options.ConnectionString = dbConnectionString;
        });

        services.Configure<RedisOptions>(options =>
        {
            configuration.GetSection(RedisOptions.SectionName).Bind(options);
            options.ConnectionString = redisConnectionString;
        });

        services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
        services.AddScoped<IReservationTimeoutRepository, ReservationTimeoutRepository>();

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var configOptions = ConfigurationOptions.Parse(redisConnectionString);
            configOptions.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(configOptions);
        });

        services.AddSingleton<ISeatLockManager, SeatLockManager>();

        return services;
    }
}
