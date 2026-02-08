using Microsoft.EntityFrameworkCore;
using WebAPI.Data.Contexts;
using WebAPI.Data.Factories;
using WebAPI.Models;

namespace WebAPI.Services;

/// <summary>
/// Service for managing and monitoring shard health and status.
/// </summary>
public interface IShardService
{
    Task<List<ShardInfoDto>> GetAllShardsAsync();
    Task<ShardInfoDto?> GetShardAsync(int shardId);
    Task RefreshShardStatusAsync();
    Task InitializeShardStatusAsync();
}

public class ShardService : IShardService
{
    private readonly IDbContextFactory<ShardDbContext> _contextFactory;
    private readonly MetadataDbContext _metadataContext;
    private readonly ILogger<ShardService> _logger;

    public ShardService(
        IDbContextFactory<ShardDbContext> contextFactory,
        MetadataDbContext metadataContext,
        ILogger<ShardService> logger)
    {
        _contextFactory = contextFactory;
        _metadataContext = metadataContext;
        _logger = logger;
    }

    /// <summary>
    /// Gets status information for all shards including user counts and health.
    /// </summary>
    public async Task<List<ShardInfoDto>> GetAllShardsAsync()
    {
        var shards = new List<ShardInfoDto>();
        var statuses = await _metadataContext.ShardStatuses.ToListAsync();

        foreach (var status in statuses)
        {
            var info = new ShardInfoDto
            {
                ShardId = status.ShardId,
                Name = status.ShardName,
                UserCount = status.UserCount,
                IsHealthy = status.IsHealthy,
                AverageLatencyMs = status.AverageQueryLatencyMs,
                ConnectionHost = status.ShardId == 0 ? "localhost" : $"shard-{status.ShardId}",
                Port = status.ShardId switch
                {
                    0 => 5432,
                    1 => 5433,
                    2 => 5434,
                    3 => 5435,
                    _ => 5432
                }
            };
            shards.Add(info);
        }

        return shards.OrderBy(s => s.ShardId).ToList();
    }

    /// <summary>
    /// Gets detailed information about a specific shard.
    /// </summary>
    public async Task<ShardInfoDto?> GetShardAsync(int shardId)
    {
        var status = await _metadataContext.ShardStatuses.FindAsync(shardId);
        if (status == null) return null;

        return new ShardInfoDto
        {
            ShardId = status.ShardId,
            Name = status.ShardName,
            UserCount = status.UserCount,
            IsHealthy = status.IsHealthy,
            AverageLatencyMs = status.AverageQueryLatencyMs,
            ConnectionHost = $"shard-{shardId}",
            Port = shardId switch
            {
                0 => 5432,
                1 => 5433,
                2 => 5434,
                3 => 5435,
                _ => 5432
            }
        };
    }

    /// <summary>
    /// Refreshes shard status by querying each shard for user count and latency.
    /// </summary>
    public async Task RefreshShardStatusAsync()
    {
        _logger.LogInformation("Refreshing shard status...");

        for (int shardId = 1; shardId <= 3; shardId++)
        {
            try
            {
                using var context = _contextFactory.CreateContext(shardId);
                var sw = System.Diagnostics.Stopwatch.StartNew();

                var userCount = await context.Users.CountAsync();
                var healthCheck = await context.Users.AnyAsync();

                sw.Stop();

                var status = await _metadataContext.ShardStatuses.FindAsync(shardId);
                if (status == null)
                {
                    status = new ShardStatus
                    {
                        ShardId = shardId,
                        ShardName = $"Shard-{shardId}"
                    };
                    _metadataContext.ShardStatuses.Add(status);
                }

                status.UserCount = userCount;
                status.IsHealthy = healthCheck;
                status.LastHealthCheck = DateTime.UtcNow;
                status.AverageQueryLatencyMs = sw.ElapsedMilliseconds;
                status.LastUpdated = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to check health of shard {ShardId}", shardId);
                var status = await _metadataContext.ShardStatuses.FindAsync(shardId);
                if (status != null)
                {
                    status.IsHealthy = false;
                    status.LastHealthCheck = DateTime.UtcNow;
                }
            }
        }

        await _metadataContext.SaveChangesAsync();
        _logger.LogInformation("Shard status refresh complete");
    }

    /// <summary>
    /// Initializes shard status entries in the metadata database.
    /// </summary>
    public async Task InitializeShardStatusAsync()
    {
        for (int shardId = 0; shardId <= 3; shardId++)
        {
            var exists = await _metadataContext.ShardStatuses.AnyAsync(s => s.ShardId == shardId);
            if (!exists)
            {
                var status = new ShardStatus
                {
                    ShardId = shardId,
                    ShardName = shardId == 0 ? "Metadata" : $"Shard-{shardId}",
                    IsHealthy = true,
                    LastHealthCheck = DateTime.UtcNow
                };
                _metadataContext.ShardStatuses.Add(status);
            }
        }

        await _metadataContext.SaveChangesAsync();
    }
}
