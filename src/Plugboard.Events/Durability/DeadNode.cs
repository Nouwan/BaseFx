using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Plugboard.Events;

[Event("plugboard.dead-node-check-due")]
internal sealed record DeadNodeCheckDue;

[Event("plugboard.dead-node-found")]
internal sealed record DeadNodeFound(NodeId Node);

internal static class DeadNode
{
    [Subscribe]
    internal static void Subscribe(SubscriptionsBuilder events)
    {
        events.Subscribe("plugboard.dead-node-check", CheckAsync).NotDurable().WithWorkers(1);
        events.Subscribe("plugboard.dead-node-release", ReleaseAsync).NotDurable().WithWorkers(1);
    }

    internal static async Task CheckAsync(DeadNodeCheckDue due, Func<IEventStoreContext> createContext, EventPublisher publisher,
        IOptions<PlugboardEventsOptions> options, TimeProvider time, CancellationToken ct)
    {
        DateTimeOffset lastSeenBefore = time.GetUtcNow() - options.Value.NodeTimeout;
        await using IEventStoreContext context = createContext();

        NodeId[] deadNodes = await context.Nodes
            .Where(eventNode => eventNode.LastSeen < lastSeenBefore)
            .Select(eventNode => eventNode.Id)
            .ToArrayAsync(ct)
            .ConfigureAwait(false);

        foreach (NodeId deadNode in deadNodes)
        {
            await publisher.PublishAsync(new DeadNodeFound(deadNode), ct).ConfigureAwait(false);
        }
    }

    internal static async Task ReleaseAsync(DeadNodeFound found, Func<IEventStoreContext> createContext, TimeProvider time, CancellationToken ct)
    {
        await using IEventStoreContext context = createContext();
        await context.ReleaseEventsAsync(found.Node, time, ct).ConfigureAwait(false);
        await context.RemoveNodeAsync(found.Node, time, ct).ConfigureAwait(false);
    }
}