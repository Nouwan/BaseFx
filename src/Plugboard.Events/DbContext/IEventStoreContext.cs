using Microsoft.EntityFrameworkCore;

namespace Plugboard.Events;

/// <summary>
/// The one context that owns the event tables: its migrations create them, and the subscriptions store their outcomes on it. Given to
/// <c>AddPlugboardEvents</c>.
/// </summary>
public interface IEventStoreContext : IAsyncDisposable
{
    /// <summary>The deliveries that failed for the last time.</summary>
    DbSet<DeadLetter> DeadLetters { get; }

    /// <summary>The nodes running subscriptions and their last heartbeat.</summary>
    DbSet<EventNode> Nodes { get; }

    /// <summary>The deliveries that are not finished, one per event and durable subscription.</summary>
    DbSet<EventDelivery> Deliveries { get; }

    /// <summary>Saves the tracked changes; every <see cref="DbContext"/> already has it.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}