using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAPI.Models;

/// <summary>
/// Maps users to their shard locations.
/// Stored in the metadata database (shard-0) for fast lookups.
/// </summary>
public class UserShardMapping
{
    [Key]
    public Guid UserId { get; set; }

    /// <summary>
    /// The shard ID (1, 2, or 3) where the user data is stored
    /// </summary>
    public int ShardId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The hash value used to determine shard placement
    /// Useful for debugging and understanding sharding behavior
    /// </summary>
    public long HashValue { get; set; }
}

/// <summary>
/// Tracks the status and metrics of each shard.
/// </summary>
public class ShardStatus
{
    [Key]
    public int ShardId { get; set; }

    [Required]
    [MaxLength(50)]
    public string ShardName { get; set; } = string.Empty;

    public int UserCount { get; set; }

    public bool IsHealthy { get; set; } = true;

    public DateTime? LastHealthCheck { get; set; }

    public double AverageQueryLatencyMs { get; set; }

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// DTO for shard information response.
/// </summary>
public class ShardInfoDto
{
    public int ShardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int UserCount { get; set; }
    public bool IsHealthy { get; set; }
    public double AverageLatencyMs { get; set; }
    public string ConnectionHost { get; set; } = string.Empty;
    public int Port { get; set; }
}

/// <summary>
/// Response for cross-shard queries showing results from multiple shards.
/// </summary>
public class CrossShardQueryResult<T>
{
    public List<ShardResult<T>> Results { get; set; } = new();
    public int TotalResults { get; set; }
    public long TotalQueryTimeMs { get; set; }
    public Dictionary<int, long> LatencyPerShard { get; set; } = new();
}

/// <summary>
/// Result from a single shard in a cross-shard query.
/// </summary>
public class ShardResult<T>
{
    public int ShardId { get; set; }
    public string ShardName { get; set; } = string.Empty;
    public List<T> Data { get; set; } = new();
    public long QueryTimeMs { get; set; }
}
