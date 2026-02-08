using Bogus;
using Microsoft.EntityFrameworkCore;
using WebAPI.Configuration;
using WebAPI.Data.Contexts;
using WebAPI.Data.Factories;
using WebAPI.Models;

namespace Seeder;

public class Program
{
    private const int TOTAL_USERS = 1_000_000;
    private const int BATCH_SIZE = 10_000;
    private const int TOTAL_SHARDS = 3;

    public static async Task Main(string[] args)
    {
        Console.WriteLine("===========================================");
        Console.WriteLine("   Database Sharding Seeder - 1M Users   ");
        Console.WriteLine("===========================================");
        Console.WriteLine();

        var shardConfig = new ShardConfiguration
        {
            DataShards = new List<string>
            {
                "Host=localhost;Port=5433;Database=shard_1;Username=admin;Password=password",
                "Host=localhost;Port=5434;Database=shard_2;Username=admin;Password=password",
                "Host=localhost;Port=5435;Database=shard_3;Username=admin;Password=password"
            }
        };

        var router = new ShardRouter(shardConfig.DataShards);
        var factory = new ShardDbContextFactory(router, shardConfig.DataShards);

        Console.WriteLine($"Target: {TOTAL_USERS:N0} users across {TOTAL_SHARDS} shards");
        Console.WriteLine($"Batch size: {BATCH_SIZE:N0}");
        Console.WriteLine();

        Console.Write("Initializing database contexts... ");
        await InitializeDatabasesAsync(factory);
        Console.WriteLine("Done!");

        Console.WriteLine();
        Console.WriteLine("Generating users... (this may take a few minutes)");
        Console.WriteLine();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var distribution = await SeedUsersAsync(factory, router);
        sw.Stop();

        Console.WriteLine();
        Console.WriteLine("===========================================");
        Console.WriteLine("   Seeding Complete!");
        Console.WriteLine("===========================================");
        Console.WriteLine($"Total time: {sw.Elapsed.TotalMinutes:F2} minutes");
        Console.WriteLine();
        Console.WriteLine("Shard Distribution:");
        foreach (var (shardId, count) in distribution.OrderBy(kv => kv.Key))
        {
            var percentage = (double)count / TOTAL_USERS * 100;
            Console.WriteLine($"  Shard-{shardId}: {count:N0} users ({percentage:F1}%)");
        }
        Console.WriteLine();
        Console.WriteLine("Expected distribution: ~33.3% per shard (hash-based)");
        Console.WriteLine();

        Console.Write("Updating shard status in metadata... ");
        await UpdateShardStatusAsync(distribution);
        Console.WriteLine("Done!");
        Console.WriteLine();
        Console.WriteLine("Seeder completed successfully!");
    }

    private static async Task InitializeDatabasesAsync(IDbContextFactory<ShardDbContext> factory)
    {
        for (int shardId = 1; shardId <= TOTAL_SHARDS; shardId++)
        {
            using var context = factory.CreateContext(shardId);
            await context.Database.EnsureCreatedAsync();
        }
    }

    private static async Task<Dictionary<int, int>> SeedUsersAsync(
        IDbContextFactory<ShardDbContext> factory,
        IShardRouter router)
    {
        var distribution = new Dictionary<int, int>();
        for (int i = 1; i <= TOTAL_SHARDS; i++)
            distribution[i] = 0;

        var countryCodes = new[] { "US", "UK", "CA", "AU", "DE", "FR", "JP", "BR", "IN", "MX", "ES", "IT" };
        var companies = new[] { "Acme Corp", "TechStart Inc", "Global Industries", "DataFlow LLC", "CloudNine Systems",
            "InnovateTech", "NextGen Solutions", "Digital First", "SmartData Co", "FutureWorks" };
        var interests = new[] { "Technology", "Sports", "Music", "Travel", "Gaming", "Reading", "Cooking", "Fitness",
            "Photography", "Art", "Science", "Business" };

        var userFaker = new Faker<User>()
            .RuleFor(u => u.Id, f => f.Random.Guid())
            .RuleFor(u => u.FirstName, f => f.Person.FirstName)
            .RuleFor(u => u.LastName, f => f.Person.LastName)
            .RuleFor(u => u.Email, (f, u) => f.Internet.Email(u.FirstName, u.LastName))
            .RuleFor(u => u.Country, f => f.Random.ArrayElement(countryCodes))
            .RuleFor(u => u.Company, f => f.Random.ArrayElement(companies))
            .RuleFor(u => u.CreatedAt, f => f.Date.Past(2))
            .RuleFor(u => u.ShardId, f => f.Random.Number(1, TOTAL_SHARDS));

        var processed = 0;
        var lastPercent = 0;

        while (processed < TOTAL_USERS)
        {
            var currentBatch = Math.Min(BATCH_SIZE, TOTAL_USERS - processed);
            var batch = new List<User>(currentBatch);

            for (int i = 0; i < currentBatch; i++)
            {
                var user = userFaker.Generate();
                user.ShardId = router.GetShardId(user.Id);
                distribution[user.ShardId]++;
                batch.Add(user);
            }

            using var context = factory.CreateContext(batch[0].ShardId);
            context.Users.AddRange(batch);
            await context.SaveChangesAsync();

            processed += currentBatch;

            var percent = (processed * 100) / TOTAL_USERS;
            if (percent > lastPercent)
            {
                Console.WriteLine($"  Progress: {percent}% ({processed:N0}/{TOTAL_USERS:N0})");
                lastPercent = percent;
            }
        }

        return distribution;
    }

    private static async Task UpdateShardStatusAsync(Dictionary<int, int> distribution)
    {
        var connectionString = "Host=localhost;Port=5432;Database=shard_meta;Username=admin;Password=password";
        var optionsBuilder = new DbContextOptionsBuilder<MetadataDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        using var context = new MetadataDbContext(optionsBuilder.Options);
        await context.Database.EnsureCreatedAsync();

        foreach (var (shardId, count) in distribution)
        {
            var status = await context.ShardStatuses.FindAsync(shardId);
            if (status == null)
            {
                status = new ShardStatus
                {
                    ShardId = shardId,
                    ShardName = $"Shard-{shardId}"
                };
                context.ShardStatuses.Add(status);
            }
            status.UserCount = count;
            status.IsHealthy = true;
            status.LastHealthCheck = DateTime.UtcNow;
            status.LastUpdated = DateTime.UtcNow;
        }

        await context.SaveChangesAsync();
    }
}
