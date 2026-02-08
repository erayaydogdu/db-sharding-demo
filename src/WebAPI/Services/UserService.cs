using Microsoft.EntityFrameworkCore;
using WebAPI.Data.Contexts;
using WebAPI.Data.Factories;
using WebAPI.Models;

namespace WebAPI.Services;

/// <summary>
/// Service for managing users across multiple shards.
/// Handles shard routing, cross-shard queries, and data distribution.
/// </summary>
public interface IUserService
{
    Task<User> CreateUserAsync(User user);
    Task<User?> GetUserByIdAsync(Guid userId);
    Task<List<User>> GetAllUsersAsync();
    Task<List<User>> GetUsersByShardAsync(int shardId);
    Task<CrossShardQueryResult<User>> SearchUsersByCountryAsync(string country);
    Task<CrossShardQueryResult<User>> GetUsersByAgeRangeAsync(int minAge, int maxAge);
    Task<CrossShardQueryResult<User>> GetAllUsersCrossShardAsync();
    Task<bool> UpdateUserAsync(User user);
    Task<bool> DeleteUserAsync(Guid userId);
    Task<Dictionary<int, int>> GetShardDistributionAsync();
}

public class UserService : IUserService
{
    private readonly IDbContextFactory<ShardDbContext> _contextFactory;
    private readonly IShardRouter _router;
    private readonly MetadataDbContext _metadataContext;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IDbContextFactory<ShardDbContext> contextFactory,
        IShardRouter router,
        MetadataDbContext metadataContext,
        ILogger<UserService> logger)
    {
        _contextFactory = contextFactory;
        _router = router;
        _metadataContext = metadataContext;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new user and stores them in the appropriate shard.
    /// The shard is determined by hashing the user ID.
    /// </summary>
    public async Task<User> CreateUserAsync(User user)
    {
        if (user.Id == Guid.Empty)
            user.Id = Guid.NewGuid();

        user.ShardId = _router.GetShardId(user.Id);
        user.CreatedAt = DateTime.UtcNow;

        _logger.LogInformation("Creating user {UserId} on shard {ShardId}", user.Id, user.ShardId);

        using var context = _contextFactory.CreateContext(user.ShardId);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        var hashValue = Math.Abs(user.Id.GetHashCode());
        var mapping = new UserShardMapping
        {
            UserId = user.Id,
            ShardId = user.ShardId,
            HashValue = hashValue,
            CreatedAt = DateTime.UtcNow
        };

        await _metadataContext.UserShardMappings.AddAsync(mapping);
        await _metadataContext.SaveChangesAsync();

        return user;
    }

    /// <summary>
    /// Retrieves a user by their ID from the correct shard.
    /// The shard is calculated from the user ID hash.
    /// </summary>
    public async Task<User?> GetUserByIdAsync(Guid userId)
    {
        var shardId = _router.GetShardId(userId);
        _logger.LogDebug("Fetching user {UserId} from shard {ShardId}", userId, shardId);

        using var context = _contextFactory.CreateContext(shardId);
        return await context.Users
            .Include(u => u.Metadata)
            .FirstOrDefaultAsync(u => u.Id == userId);
    }

    /// <summary>
    /// Gets all users from a specific shard.
    /// Useful for viewing data distribution across shards.
    /// </summary>
    public async Task<List<User>> GetUsersByShardAsync(int shardId)
    {
        using var context = _contextFactory.CreateContext(shardId);
        return await context.Users
            .Include(u => u.Metadata)
            .OrderBy(u => u.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all users across all shards.
    /// This is a cross-shard query that queries each shard sequentially.
    /// </summary>
    public async Task<List<User>> GetAllUsersAsync()
    {
        var result = await GetAllUsersCrossShardAsync();
        return result.Results.SelectMany(r => r.Data).ToList();
    }

    /// <summary>
    /// Cross-shard query: Searches for users by country across all shards.
    /// Queries each shard in parallel for better performance.
    ///
    /// Cross-shard querying patterns:
    /// 1. Fan-out: Query all shards and aggregate results
    /// 2. Parallel execution: Use Task.WhenAll for concurrent queries
    /// 3. Result merging: Combine results from all shards
    /// </summary>
    public async Task<CrossShardQueryResult<User>> SearchUsersByCountryAsync(string country)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var tasks = new List<Task<ShardResult<User>>>();
        var latencyPerShard = new Dictionary<int, long>();

        _logger.LogInformation("Searching users with country '{Country}' across {ShardCount} shards", country, _router.TotalShards);

        for (int shardId = 1; shardId <= _router.TotalShards; shardId++)
        {
            var shard = shardId;
            tasks.Add(QueryShardAsync(shard, async ctx =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var users = await ctx.Users
                    .Where(u => u.Country != null && u.Country.ToLower() == country.ToLower())
                    .Include(u => u.Metadata)
                    .ToListAsync();
                sw.Stop();
                return (users, sw.ElapsedMilliseconds);
            }));
        }

        var shardResults = await Task.WhenAll(tasks);
        stopwatch.Stop();

        var results = shardResults.Select(r => new ShardResult<User>
        {
            ShardId = r.ShardId,
            ShardName = $"Shard-{r.ShardId}",
            Data = r.Data,
            QueryTimeMs = r.QueryTimeMs
        }).ToList();

        return new CrossShardQueryResult<User>
        {
            Results = results,
            TotalResults = results.Sum(r => r.Data.Count),
            TotalQueryTimeMs = stopwatch.ElapsedMilliseconds,
            LatencyPerShard = results.ToDictionary(r => r.ShardId, r => r.QueryTimeMs)
        };
    }

    /// <summary>
    /// Cross-shard query: Gets users within an age range.
    /// Note: Age is stored in JSONB metadata, requiring special queries.
    /// </summary>
    public async Task<CrossShardQueryResult<User>> GetUsersByAgeRangeAsync(int minAge, int maxAge)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var tasks = new List<Task<ShardResult<User>>>();

        for (int shardId = 1; shardId <= _router.TotalShards; shardId++)
        {
            var shard = shardId;
            tasks.Add(QueryShardAsync(shard, async ctx =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var users = await ctx.Users
                    .Where(u => u.Metadata != null &&
                           EF.Functions.JsonContained(u.Metadata.Age.ToString() ?? "", $"\"{minAge} TO {maxAge}\""))
                    .Include(u => u.Metadata)
                    .ToListAsync();
                sw.Stop();
                return (users, sw.ElapsedMilliseconds);
            }));
        }

        var shardResults = await Task.WhenAll(tasks);
        stopwatch.Stop();

        return new CrossShardQueryResult<User>
        {
            Results = shardResults.Select(r => new ShardResult<User>
            {
                ShardId = r.ShardId,
                ShardName = $"Shard-{r.ShardId}",
                Data = r.Data,
                QueryTimeMs = r.QueryTimeMs
            }).ToList(),
            TotalResults = shardResults.Sum(r => r.Data.Count),
            TotalQueryTimeMs = stopwatch.ElapsedMilliseconds
        };
    }

    /// <summary>
    /// Cross-shard query: Fetches all users from all shards.
    /// Shows the fan-out pattern for distributed queries.
    /// </summary>
    public async Task<CrossShardQueryResult<User>> GetAllUsersCrossShardAsync()
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var tasks = new List<Task<ShardResult<User>>>();

        _logger.LogInformation("Fetching all users from {ShardCount} shards", _router.TotalShards);

        for (int shardId = 1; shardId <= _router.TotalShards; shardId++)
        {
            var shard = shardId;
            tasks.Add(QueryShardAsync(shard, async ctx =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var users = await ctx.Users
                    .Include(u => u.Metadata)
                    .OrderBy(u => u.Id)
                    .ToListAsync();
                sw.Stop();
                return (users, sw.ElapsedMilliseconds);
            }));
        }

        var shardResults = await Task.WhenAll(tasks);
        stopwatch.Stop();

        return new CrossShardQueryResult<User>
        {
            Results = shardResults.Select(r => new ShardResult<User>
            {
                ShardId = r.ShardId,
                ShardName = $"Shard-{r.ShardId}",
                Data = r.Data,
                QueryTimeMs = r.QueryTimeMs
            }).ToList(),
            TotalResults = shardResults.Sum(r => r.Data.Count),
            TotalQueryTimeMs = stopwatch.ElapsedMilliseconds,
            LatencyPerShard = shardResults.ToDictionary(r => r.ShardId, r => r.QueryTimeMs)
        };
    }

    /// <summary>
    /// Gets the distribution of users across shards.
    /// Important for verifying even hash distribution.
    /// </summary>
    public async Task<Dictionary<int, int>> GetShardDistributionAsync()
    {
        var distribution = new Dictionary<int, int>();
        for (int shardId = 1; shardId <= _router.TotalShards; shardId++)
        {
            using var context = _contextFactory.CreateContext(shardId);
            var count = await context.Users.CountAsync();
            distribution[shardId] = count;
        }
        return distribution;
    }

    public async Task<bool> UpdateUserAsync(User user)
    {
        var shardId = _router.GetShardId(user.Id);

        using var context = _contextFactory.CreateContext(shardId);
        user.UpdatedAt = DateTime.UtcNow;
        context.Users.Update(user);
        return await context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteUserAsync(Guid userId)
    {
        var shardId = _router.GetShardId(userId);

        using var context = _contextFactory.CreateContext(shardId);
        var user = await context.Users.FindAsync(userId);
        if (user == null) return false;

        context.Users.Remove(user);
        var deleted = await context.SaveChangesAsync() > 0;

        if (deleted)
        {
            var mapping = await _metadataContext.UserShardMappings.FindAsync(userId);
            if (mapping != null)
            {
                _metadataContext.UserShardMappings.Remove(mapping);
                await _metadataContext.SaveChangesAsync();
            }
        }

        return deleted;
    }

    private async Task<ShardResult<T>> QueryShardAsync<T>(int shardId, Func<ShardDbContext, Task<(List<T> data, long latencyMs)>> query)
    {
        using var context = _contextFactory.CreateContext(shardId);
        var (data, latencyMs) = await query(context);
        return new ShardResult<T> { ShardId = shardId, Data = data, QueryTimeMs = latencyMs };
    }
}
