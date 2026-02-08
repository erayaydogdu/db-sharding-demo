using Microsoft.AspNetCore.Mvc;
using WebAPI.Services;

namespace WebAPI.Controllers;

/// <summary>
/// API controller for shard management and monitoring.
/// Demonstrates how to work with multiple database shards.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ShardsController : ControllerBase
{
    private readonly IShardService _shardService;
    private readonly IUserService _userService;
    private readonly ILogger<ShardsController> _logger;

    public ShardsController(IShardService shardService, IUserService userService, ILogger<ShardsController> logger)
    {
        _shardService = shardService;
        _userService = userService;
        _logger = logger;
    }

    /// <summary>
    /// Gets information about all shards including health status and user counts.
    /// This endpoint helps visualize the distributed nature of the database.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<ShardInfoDto>>> GetAllShards()
    {
        var shards = await _shardService.GetAllShardsAsync();
        return Ok(shards);
    }

    /// <summary>
    /// Gets detailed information about a specific shard.
    /// </summary>
    [HttpGet("{shardId}")]
    public async Task<ActionResult<ShardInfoDto>> GetShard(int shardId)
    {
        if (shardId < 0 || shardId > 3)
            return BadRequest("Shard ID must be between 0 and 3");

        var shard = await _shardService.GetShardAsync(shardId);
        if (shard == null)
            return NotFound($"Shard {shardId} not found");

        return Ok(shard);
    }

    /// <summary>
    /// Gets the distribution of users across all shards.
    /// Shows how the hash function distributes data evenly.
    /// </summary>
    [HttpGet("distribution")]
    public async Task<ActionResult<Dictionary<int, int>>> GetDistribution()
    {
        var distribution = await _userService.GetShardDistributionAsync();
        return Ok(distribution);
    }

    /// <summary>
    /// Refreshes the health status of all shards.
    /// Useful for updating shard metrics after seed data is loaded.
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshShards()
    {
        await _shardService.RefreshShardStatusAsync();
        return Ok(new { message = "Shard status refreshed", timestamp = DateTime.UtcNow });
    }

    /// <summary>
    /// Initializes shard status entries in the metadata database.
    /// Call this after running migrations.
    /// </summary>
    [HttpPost("initialize")]
    public async Task<IActionResult> InitializeShards()
    {
        await _shardService.InitializeShardStatusAsync();
        return Ok(new { message = "Shard status initialized", timestamp = DateTime.UtcNow });
    }

    /// <summary>
    /// Gets all users from a specific shard.
    /// This endpoint demonstrates single-shard queries.
    /// </summary>
    [HttpGet("{shardId}/users")]
    public async Task<ActionResult<List<UserDto>>> GetShardUsers(int shardId)
    {
        if (shardId < 1 || shardId > 3)
            return BadRequest("Data shard ID must be between 1 and 3");

        var users = await _userService.GetUsersByShardAsync(shardId);
        return Ok(users.Select(MapToDto));
    }
}

/// <summary>
/// DTO for User entity in API responses.
/// </summary>
public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Country,
    string? Company,
    int ShardId,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public static class UserDtoMapper
{
    public static UserDto MapToDto(this User user) => new(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email,
        user.Country,
        user.Company,
        user.ShardId,
        user.CreatedAt,
        user.UpdatedAt
    );
}
