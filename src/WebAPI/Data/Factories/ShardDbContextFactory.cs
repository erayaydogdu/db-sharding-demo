using Microsoft.EntityFrameworkCore;
using WebAPI.Data.Contexts;

namespace WebAPI.Data.Factories;

/// <summary>
/// Interface for shard routing operations.
/// </summary>
public interface IShardRouter
{
    /// <summary>
    /// Gets the shard ID for a given user ID using hash-based routing.
    /// Formula: shardId = |hash(userId)| % totalShards + 1
    /// </summary>
    int GetShardId(Guid userId);

    /// <summary>
    /// Gets the connection string for a specific shard.
    /// </summary>
    string GetConnectionString(int shardId);

    /// <summary>
    /// Gets all data shard connection strings.
    /// </summary>
    List<string> GetAllShardConnectionStrings();

    /// <summary>
    /// Gets the total number of data shards.
    /// </summary>
    int TotalShards { get; }
}

/// <summary>
/// Implements hash-based sharding for distributing users across shards.
/// Consistent hashing ensures a user always goes to the same shard.
/// </summary>
public class ShardRouter : IShardRouter
{
    private readonly List<string> _connectionStrings;
    private readonly int _totalShards;

    public ShardRouter(List<string> connectionStrings)
    {
        _connectionStrings = connectionStrings;
        _totalShards = connectionStrings.Count;
    }

    /// <summary>
    /// Routes a user to a specific shard using hash-based distribution.
    /// The hash function ensures consistent mapping - same user always goes to same shard.
    ///
    /// Hash-based sharding formula:
    /// 1. Get the hash code of the user ID
    /// 2. Take absolute value to handle negative hash codes
    /// 3. Modulo by total shards to get shard index (0-based)
    /// 4. Add 1 to get shard ID (1-based for data shards)
    ///
    /// Example: If userId hash is 123456789 and we have 3 shards:
    ///   shardIndex = |123456789| % 3 = 0
    ///   shardId = 0 + 1 = 1 (user goes to shard-1)
    /// </summary>
    /// <param name="userId">The unique identifier of the user</param>
    /// <returns>The shard ID (1, 2, or 3) where the user should be stored</returns>
    public int GetShardId(Guid userId)
    {
        var hash = userId.GetHashCode();
        var absoluteHash = Math.Abs(hash);
        var shardIndex = absoluteHash % _totalShards;
        return shardIndex + 1;
    }

    /// <summary>
    /// Gets the connection string for the specified shard.
    /// </summary>
    public string GetConnectionString(int shardId)
    {
        if (shardId < 1 || shardId > _totalShards)
            throw new ArgumentOutOfRangeException(nameof(shardId), $"Shard ID must be between 1 and {_totalShards}");

        return _connectionStrings[shardId - 1];
    }

    /// <summary>
    /// Gets all data shard connection strings.
    /// </summary>
    public List<string> GetAllShardConnectionStrings() => _connectionStrings;

    /// <summary>
    /// Total number of data shards available.
    /// </summary>
    public int TotalShards => _totalShards;
}

/// <summary>
/// Factory interface for creating DbContext instances with dynamic connection strings.
/// </summary>
public interface IDbContextFactory<TContext> where TContext : DbContext
{
    TContext CreateContext(int shardId);
}

/// <summary>
/// Factory implementation for creating ShardDbContext instances.
/// </summary>
public class ShardDbContextFactory : IDbContextFactory<ShardDbContext>
{
    private readonly IShardRouter _router;
    private readonly List<string> _connectionStrings;
    private readonly IServiceProvider _serviceProvider;

    public ShardDbContextFactory(IShardRouter router, List<string> connectionStrings)
    {
        _router = router;
        _connectionStrings = connectionStrings;
    }

    /// <summary>
    /// Creates a new ShardDbContext for the specified shard.
    /// </summary>
    public ShardDbContext CreateContext(int shardId)
    {
        var connectionString = _router.GetConnectionString(shardId);
        var optionsBuilder = new DbContextOptionsBuilder<ShardDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new ShardDbContext(optionsBuilder.Options, connectionString);
    }
}
