using Microsoft.EntityFrameworkCore;

namespace Plugboard.Events;

public static class EventStoreExtensions
{
    private static readonly Backoff Backoff = new(
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromMinutes(60));

    extension(IEventStoreContext context)
    {
        /// <summary>
        /// Retries a dead letter by turning it back into a delivery
        /// </summary>
        /// <param name="deadLetter">Dead letter to retry</param>
        /// <param name="ct">Cancellation token</param>
        public async Task RetryDeadLetterAsync(DeadLetter deadLetter, CancellationToken ct)
        {
            context.DeadLetters.Remove(deadLetter);
            context.Deliveries.Add(EventDelivery.RetryDeadLetter(deadLetter));
            await context.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        internal async Task BeatAsync(NodeId node, TimeProvider time, CancellationToken ct)
        {
            DateTimeOffset now = time.GetUtcNow();

            int seen = await context.Nodes
                .Where(eventNode => eventNode.Id == node)
                .ExecuteUpdateAsync(setters => setters.SetProperty(eventNode => eventNode.LastSeen, now), ct)
                .ConfigureAwait(false);

            if (seen == 0)
            {
                context.Nodes.Add(new EventNode { Id = node, LastSeen = now });
                await context.SaveChangesAsync(ct).ConfigureAwait(false);
            }
        }

        internal Task<int> ReleaseEventsAsync(NodeId node, TimeProvider time, CancellationToken ct)
        {
            DateTimeOffset now = time.GetUtcNow();
            NodeId? nobody = null;

            return context.Deliveries
                .Where(delivery => delivery.LockedBy == node)
                .ExecuteUpdateRetryAsync(setters => setters
                    .SetProperty(delivery => delivery.LockedBy, nobody)
                    .SetProperty(delivery => delivery.UpdatedAt, now), time, ct);
        }

        internal Task<int> RemoveNodeAsync(NodeId node, TimeProvider time, CancellationToken ct) =>
            context.Nodes
                .Where(eventNode => eventNode.Id == node)
                .ExecuteDeleteRetryAsync(time, ct);

        private IQueryable<EventDelivery> WhereUnchanged(EventDelivery delivery)
        {
            Guid id = delivery.Id;
            NodeId? lockedBy = delivery.LockedBy;
            int attempts = delivery.Attempts;

            return context.Deliveries
                .Where(stored => (stored.Id == id) && (stored.LockedBy == lockedBy) && (stored.Attempts == attempts));
        }

        internal Task<int> FinishAsync(EventDelivery delivery, TimeProvider time, CancellationToken ct) =>
            context.WhereUnchanged(delivery).ExecuteDeleteRetryAsync(time, ct);

        internal Task<int> RetryAsync(EventDelivery delivery, TimeProvider time, CancellationToken ct)
        {
            DateTimeOffset now = time.GetUtcNow();
            DateTimeOffset? notBefore = now + Backoff.Delay(delivery.Attempts);

            return context.WhereUnchanged(delivery)
                .ExecuteUpdateRetryAsync(setters => setters
                    .SetProperty(stored => stored.NotBefore, notBefore)
                    .SetProperty(stored => stored.UpdatedAt, now), time, ct);
        }

        internal Task<bool> DeadLetterAsync(EventDelivery delivery, string error, TimeProvider time, CancellationToken ct)
        {
            context.Deliveries.Remove(delivery);
            context.DeadLetters.Add(DeadLetter.Create(delivery, error, time.GetUtcNow()));
            return context.SaveChangesRetryAsync(time, ct);
        }

        internal async Task<int> ReserveAsync(EventDelivery delivery, NodeId node, TimeProvider time, CancellationToken ct)
        {
            DateTimeOffset now = time.GetUtcNow();
            NodeId? lockedBy = node;
            DateTimeOffset? notBefore = null;

            int reserved = await context.WhereUnchanged(delivery)
                .ExecuteUpdateRetryAsync(setters => setters
                    .SetProperty(stored => stored.LockedBy, lockedBy)
                    .SetProperty(stored => stored.NotBefore, notBefore)
                    .SetProperty(stored => stored.Attempts, stored => stored.Attempts + 1)
                    .SetProperty(stored => stored.UpdatedAt, now), time, ct)
                .ConfigureAwait(false);

            if (reserved == 1)
            {
                delivery.Reserve(node, now);
            }

            return reserved;
        }
    }
}