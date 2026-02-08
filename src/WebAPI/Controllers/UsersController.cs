using Microsoft.AspNetCore.Mvc;
using WebAPI.Services;

namespace WebAPI.Controllers;

/// <summary>
/// API controller for user CRUD operations with sharding.
/// Demonstrates how to route requests to the correct shard based on user ID.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IShardRouter _shardRouter;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserService userService, IShardRouter shardRouter, ILogger<UsersController> logger)
    {
        _userService = userService;
        _shardRouter = shardRouter;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new user. The user is automatically routed to the correct shard
    /// based on hash(User.Id) % 3 + 1.
    ///
    /// How the routing works:
    /// 1. If no ID is provided, a new GUID is generated
    /// 2. The hash of the ID determines the shard (1, 2, or 3)
    /// 3. This ensures consistent placement - same ID always goes to same shard
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserRequest request)
    {
        var user = new User
        {
            Id = request.Id ?? Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            Country = request.Country,
            Company = request.Company
        };

        var created = await _userService.CreateUserAsync(user);

        var shardId = _shardRouter.GetShardId(created.Id);
        Response.Headers["X-Shard-Routing"] = $"userId={created.Id}, hash={Math.Abs(created.Id.GetHashCode())}, shard={shardId}";
        Response.Headers["X-Shard-Id"] = shardId.ToString();

        _logger.LogInformation("Created user {UserId} on shard {ShardId}", created.Id, shardId);

        return CreatedAtAction(nameof(GetUser), new { id = created.Id }, created.MapToDto());
    }

    /// <summary>
    /// Gets a user by ID. The request is automatically routed to the correct shard.
    /// No manual shard ID needed - it's calculated from the user ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> GetUser(Guid id)
    {
        var user = await _userService.GetUserByIdAsync(id);
        if (user == null)
            return NotFound($"User {id} not found");

        var shardId = _shardRouter.GetShardId(id);
        Response.Headers["X-Shard-Id"] = shardId.ToString();

        return Ok(user.MapToDto());
    }

    /// <summary>
    /// Gets all users from all shards.
    /// This is a cross-shard query that fans out to all shards.
    ///
    /// Cross-shard query pattern:
    /// 1. Query each shard in parallel for better performance
    /// 2. Aggregate results from all shards
    /// 3. Return combined results with latency metrics per shard
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<CrossShardQueryResult<UserDto>>> GetAllUsers()
    {
        var result = await _userService.GetAllUsersCrossShardAsync();
        return Ok(new
        {
            totalResults = result.TotalResults,
            totalQueryTimeMs = result.TotalQueryTimeMs,
            latencyPerShard = result.LatencyPerShard,
            users = result.Results.SelectMany(r => r.Data).Select(u => u.MapToDto())
        });
    }

    /// <summary>
    /// Searches for users by country across all shards.
    /// Cross-shard query that aggregates results.
    /// </summary>
    [HttpGet("search/country/{country}")]
    public async Task<ActionResult<CrossShardQueryResult<UserDto>>> SearchByCountry(string country)
    {
        var result = await _userService.SearchUsersByCountryAsync(country);
        return Ok(new
        {
            searchCountry = country,
            totalResults = result.TotalResults,
            totalQueryTimeMs = result.TotalQueryTimeMs,
            latencyPerShard = result.LatencyPerShard,
            results = result.Results.Select(r => new
            {
                shardId = r.ShardId,
                shardName = r.ShardName,
                queryTimeMs = r.QueryTimeMs,
                users = r.Data.Select(u => u.MapToDto())
            })
        });
    }

    /// <summary>
    /// Updates an existing user.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<UserDto>> UpdateUser(Guid id, [FromBody] UpdateUserRequest request)
    {
        var existing = await _userService.GetUserByIdAsync(id);
        if (existing == null)
            return NotFound($"User {id} not found");

        existing.FirstName = request.FirstName ?? existing.FirstName;
        existing.LastName = request.LastName ?? existing.LastName;
        existing.Email = request.Email ?? existing.Email;
        existing.Country = request.Country ?? existing.Country;
        existing.Company = request.Company ?? existing.Company;

        var updated = await _userService.UpdateUserAsync(existing);
        if (!updated)
            return StatusCode(500, "Failed to update user");

        return Ok(existing.MapToDto());
    }

    /// <summary>
    /// Deletes a user.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var deleted = await _userService.DeleteUserAsync(id);
        if (!deleted)
            return NotFound($"User {id} not found");

        return NoContent();
    }

    /// <summary>
    /// Gets the shard routing explanation for a given user ID.
    /// Educational endpoint to understand how sharding works.
    /// </summary>
    [HttpGet("{id}/routing")]
    public ActionResult<RoutingExplanation> GetRoutingExplanation(Guid id)
    {
        var hash = id.GetHashCode();
        var absoluteHash = Math.Abs(hash);
        var shardId = _shardRouter.GetShardId(id);
        var shardIndex = shardId - 1;

        return Ok(new RoutingExplanation
        {
            UserId = id,
            HashCode = hash,
            AbsoluteHash = absoluteHash,
            TotalShards = _shardRouter.TotalShards,
            ShardIndex = shardIndex,
            ShardId = shardId,
            Formula = $"shardId = |{hash}| % {_shardRouter.TotalShards} + 1 = {absoluteHash} % {_shardRouter.TotalShards} + 1 = {shardId}"
        });
    }
}

/// <summary>
/// Request DTO for creating a user.
/// </summary>
public record CreateUserRequest(
    Guid? Id,
    string FirstName,
    string LastName,
    string Email,
    string? Country,
    string? Company
);

/// <summary>
/// Request DTO for updating a user.
/// </summary>
public record UpdateUserRequest(
    string? FirstName,
    string? LastName,
    string? Email,
    string? Country,
    string? Company
);

/// <summary>
/// Response DTO explaining how shard routing works for a user.
/// </summary>
public record RoutingExplanation(
    Guid UserId,
    int HashCode,
    int AbsoluteHash,
    int TotalShards,
    int ShardIndex,
    int ShardId,
    string Formula
);
