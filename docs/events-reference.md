# Plugboard.Events reference

Limits, advanced use and options. Read the [Plugboard.Events readme](../src/Plugboard.Events/README.md) first.

## Install

Add the package to **every project that subscribes**, also when it already gets Plugboard.Events through a project
reference. The package generates code for your project, and NuGet
[does not pass that part on](https://learn.microsoft.com/nuget/consume-packages/package-references-in-project-files#controlling-dependency-assets)
to projects that reference yours. If you forget it the project still compiles, but its handlers never run.

## Setup

- Call `AddPlugboardEvents<TContext>()` once per application. `TContext` is the context that owns the event tables:
  it implements `IEventStoreContext` and its migrations create them.
- Register that context with `AddDbContextFactory`.
- `AddEvents()` registers every `[PublishingContext]` and `[Subscribe]` method in the project that calls it.

### Modules

Mark a library as a module to register its events from another project:

```csharp
[assembly: PlugboardModule]            // Acme.Warehouse gets AddWarehouseEvents()
[assembly: PlugboardModule("Stock")]   // or pick the name: AddStockEvents()
```

Then add modules one by one:

```csharp
builder.Services
    .AddPlugboardEvents<ShopContext>()
    .AddEvents()             // this project
    .AddWarehouseEvents();   // one module
```

Or all at once. Referenced projects that are not marked as a module are skipped:

```csharp
builder.Services
    .AddPlugboardEvents<ShopContext>()
    .AddEventModules();      // this project and every referenced module
```

### More than one context

Other contexts that publish only need `[PublishingContext]`. They must use the same database as the context that owns
the event tables.

```csharp
[PublishingContext]
public sealed class WarehouseContext(DbContextOptions<WarehouseContext> options) : DbContext(options);
```

## Events

An event is a class, record or struct marked with `[Event]`. It cannot be generic or abstract. It is stored as JSON
with `System.Text.Json`, so it has to survive a round trip.

## Publishing

### Without an entity

Inject `EventPublisher` when there is no entity to publish on:

```csharp
public sealed class ImportJob(EventPublisher publisher)
{
    public Task FinishAsync(CancellationToken ct) => publisher.PublishAsync(new ImportFinished(), ct);
}
```

The event is saved on its own, outside any transaction you have open. Publish on an entity when the event and your data
must succeed or fail together.

### Transactions

Events published inside a transaction reach their handlers after the commit. A rollback discards them.

```csharp
await using var transaction = await context.Database.BeginTransactionAsync(ct);
context.Orders.Add(Order.Place(1));
await context.SaveChangesAsync(ct);
await transaction.CommitAsync(ct); // handlers start after this line
```

Start and commit the transaction on the context that saves the entity, and keep the entity tracked until the commit.
These cases do not work as you might expect:

| Case                                                            | What happens                                                                           |
|-----------------------------------------------------------------|----------------------------------------------------------------------------------------|
| `UseTransaction` with a transaction that is committed elsewhere | Durable deliveries are handled an hour or more later, the others are lost              |
| `TransactionScope`                                              | Handlers start right after `SaveChanges`, even when the scope is rolled back later     |
| `RollbackToSavepoint` after a successful save                   | The handlers still run when the transaction commits                                    |

### Transactions with `EnableRetryOnFailure`

EF Core requires you to run your own transaction
[inside the execution strategy](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency#execution-strategies-and-transactions).
Create the context and the entities, and publish the events, **inside the delegate**. Otherwise a retry saves your data
without its events.

```csharp
await using ShopContext outer = await factory.CreateDbContextAsync(ct);

await outer.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
{
    await using ShopContext context = await factory.CreateDbContextAsync(ct);
    await using var transaction = await context.Database.BeginTransactionAsync(ct);

    context.Orders.Add(Order.Place(1)); // publishes inside the delegate
    await context.SaveChangesAsync(ct);
    await transaction.CommitAsync(ct);
});
```

## Subscriptions

The name is the key of the subscription, so it must be unique. Changing the name does not update deliveries that are
already in the `BaseFx_Deliveries` or `BaseFx_DeadLetters` table: they stay there under the old name and are not handled.

Each subscription has its own queue and workers, so an event with three subscriptions gets three deliveries. Retries
and dead letters are per delivery: when one handler fails, only that delivery is retried. The order in which deliveries
are handled is not guaranteed.

An event only reaches the subscriptions that are registered **on the node that publishes it**, so register the same
subscriptions on every node that shares the database. Any of those nodes can handle a durable delivery.

### Durable: at least once

By default all subscriptions are durable. The delivery stays in your database until the handler succeeds.

- When the handler throws or runs longer than `MaxDuration`, the delivery is retried after 1, 2, 5 and 10 minutes,
  and then after 15, 30 and 60 minutes if you raise `MaxAttempts`. After the last attempt the delivery becomes a dead letter.
- Retries can start later than that: a node looks for them every 30 seconds and picks up 10 at a time.
- When a node stops or crashes, another node takes over its deliveries. A takeover counts as an attempt.
- `MaxDuration` cancels the `CancellationToken`. Pass it on, because a handler that ignores it keeps running.

**The same delivery can be handled more than once**, for example when a node crashes just after its handler finished. Make
your handlers idempotent; `SubscriptionContext.EventId` stays the same on every attempt.

### Not durable: at most once

`.NotDurable()` keeps the delivery in the memory of the node that published the event. The handler runs
once, without retries. The delivery is lost when:

- the handler fails (a warning is logged);
- the node stops or crashes first;
- 10,000 deliveries are already waiting for that subscription.

### Dead letters

Query `DeadLetters` (table `BaseFx_DeadLetters`) to see what failed and why. Retrying one gives it a fresh set of attempts:

```csharp
DeadLetter deadLetter = await context.DeadLetters.FirstAsync(letter => letter.Subscription == "send-confirmation", ct);
await context.RetryDeadLetterAsync(deadLetter, ct);
```

## Options

```csharp
builder.Services.AddPlugboardEvents<ShopContext>(options => options.Concurrency = 4);
```

| Option                   | Default    | Meaning                                                                     |
|--------------------------|------------|-----------------------------------------------------------------------------|
| `Concurrency`            | 2          | How many deliveries each subscription handles at the same time on a node    |
| `HeartbeatInterval`      | 10 seconds | How often a node reports it is alive; it counts as dead after six intervals |
| `DeadNodeCheckInterval`  | 30 seconds | How often a node looks for dead nodes                                       |
| `PostponedCheckInterval` | 30 seconds | How often a node looks for retries that are due                             |
| `UnclaimedCheckInterval` | 30 seconds | How often a node looks for deliveries to take over                          |
| `StaleCheckInterval`     | 10 minutes | How often a node looks for its own deliveries that got stuck                |
| `StaleDeliveryTimeout`   | 1 hour     | How long a delivery can go without progress before it counts as stuck       |

## Working on Plugboard?

These flow charts show what happens inside: [publishing](event-flow.md), [handling](channel-flow.md),
[durability](durability-flow.md) and [nodes](node-flow.md).
