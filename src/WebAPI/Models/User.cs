using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAPI.Models;

/// <summary>
/// Represents a user entity that is sharded across multiple databases.
/// Uses hash-based sharding to distribute users evenly.
/// </summary>
public class User
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Country { get; set; }

    [MaxLength(100)]
    public string? Company { get; set; }

    /// <summary>
    /// The shard ID where this user is stored (0 = metadata, 1-3 = data shards)
    /// This is determined by hash-based routing: shard = |hash(user.Id)| % totalShards + 1
    /// </summary>
    public int ShardId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Represents user metadata stored as JSONB in PostgreSQL.
/// Demonstrates EF Core 10's Complex Types feature.
/// </summary>
public class UserMetadata
{
    public Guid UserId { get; set; }

    [MaxLength(500)]
    public string? Bio { get; set; }

    public int? Age { get; set; }

    public List<string> Interests { get; set; } = new();

    public Dictionary<string, string> Preferences { get; set; } = new();
}
