namespace WebAPI.Configuration;

/// <summary>
/// Configuration model for sharding settings.
/// </summary>
public class ShardConfiguration
{
    public List<string> DataShards { get; set; } = new();
    public int TotalDataShards { get; set; } = 3;
}
