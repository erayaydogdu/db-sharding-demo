using Microsoft.EntityFrameworkCore;
using WebAPI.Models;

namespace WebAPI.Data.Contexts;

/// <summary>
/// Metadata database context for shard management.
/// Stored in shard-0 (shard-meta) database.
/// </summary>
public class MetadataDbContext : DbContext
{
    public MetadataDbContext(DbContextOptions<MetadataDbContext> options) : base(options) { }

    public DbSet<UserShardMapping> UserShardMappings => Set<UserShardMapping>();
    public DbSet<ShardStatus> ShardStatuses => Set<ShardStatus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserShardMapping>(entity =>
        {
            entity.ToTable("user_shard_mappings");
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.ShardId).HasColumnName("shard_id");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.HashValue).HasColumnName("hash_value");
            entity.HasIndex(e => e.ShardId);
        });

        modelBuilder.Entity<ShardStatus>(entity =>
        {
            entity.ToTable("shard_statuses");
            entity.HasKey(e => e.ShardId);
            entity.Property(e => e.ShardId).HasColumnName("shard_id");
            entity.Property(e => e.ShardName).HasColumnName("shard_name");
            entity.Property(e => e.UserCount).HasColumnName("user_count");
            entity.Property(e => e.IsHealthy).HasColumnName("is_healthy");
            entity.Property(e => e.LastHealthCheck).HasColumnName("last_health_check");
            entity.Property(e => e.AverageQueryLatencyMs).HasColumnName("avg_query_latency_ms");
            entity.Property(e => e.LastUpdated).HasColumnName("last_updated");
        });
    }
}

/// <summary>
/// Shard database context for user data.
/// Each data shard (shard-1, shard-2, shard-3) has this context.
/// </summary>
public class ShardDbContext : DbContext
{
    private readonly string _connectionString;

    public ShardDbContext(DbContextOptions<ShardDbContext> options) : base(options)
    {
        _connectionString = string.Empty;
    }

    public ShardDbContext(DbContextOptions<ShardDbContext> options, string connectionString) : base(options)
    {
        _connectionString = connectionString;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserMetadata> UserMetadata => Set<UserMetadata>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!string.IsNullOrEmpty(_connectionString))
        {
            optionsBuilder.UseNpgsql(_connectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FirstName).HasColumnName("first_name").HasMaxLength(100);
            entity.Property(e => e.LastName).HasColumnName("last_name").HasMaxLength(100);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255);
            entity.Property(e => e.Country).HasColumnName("country").HasMaxLength(50);
            entity.Property(e => e.Company).HasColumnName("company").HasMaxLength(100);
            entity.Property(e => e.ShardId).HasColumnName("shard_id");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.ShardId);
        });

        modelBuilder.Entity<UserMetadata>(entity =>
        {
            entity.ToTable("user_metadata");
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.Bio).HasColumnName("bio").HasMaxLength(500);
            entity.Property(e => e.Age).HasColumnName("age");
            entity.Property(e => e.Interests).HasColumnName("interests").HasColumnType("jsonb");
            entity.Property(e => e.Preferences).HasColumnName("preferences").HasColumnType("jsonb");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasOne(u => u.Metadata)
                  .WithOne()
                  .HasForeignKey<UserMetadata>(m => m.UserId);
        });
    }
}

/// <summary>
/// Navigation property for User to UserMetadata relationship.
/// </summary>
public partial class User
{
    public UserMetadata? Metadata { get; set; }
}
