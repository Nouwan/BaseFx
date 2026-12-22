namespace Plugboard.Events;

/// <summary>Configuration of plugboard events</summary>
public sealed class PlugboardEventsOptions
{
    internal TimeSpan NodeTimeout => HeartbeatInterval * 6;

    /// <summary>How often this node writes its heartbeat. A node that misses six in a row is marked as dead.</summary>
    public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>How often this node looks for nodes that should be declared dead.</summary>
    public TimeSpan DeadNodeCheckInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How often this node looks for its deliveries whose retry is due.</summary>
    public TimeSpan PostponedCheckInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How often this node looks for deliveries no node has claimed.</summary>
    public TimeSpan UnclaimedCheckInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How often this node checks if any deliveries are stale</summary>
    public TimeSpan StaleCheckInterval { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Duration after which a delivery is marked as stale and requeued</summary>
    public TimeSpan StaleDeliveryTimeout { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How many workers a subscription gets unless it sets its own.</summary>
    public int Concurrency { get; set; } = 2;
}