# Plugboard.Events

Plugboard events allows you to publish and subscribe one or more handlers to any object marked with the `[Event(some-event-name.v1)]` attribute. Deliveries are persisted to the database and handled in a queue

## Requirements

- .NET 10
- EF Core with a relational provider. SQL Server, PostgreSQL and SQLite are tested with the other relational providers likely to work.

## Install

```shell
dotnet add package Plugboard.Events
```

Add the package to **every project that subscribes**, not only to the application. Without it the handlers of that
project silently never run ([why](https://github.com/Nouwan/Plugboard/blob/main/docs/events-reference.md#install)).

## Setup

Add the event tables to your context and mark it with `[PublishingContext]`:

```csharp
[PublishingContext]
public sealed class ShopContext(DbContextOptions<ShopContext> options)
    : DbContext(options), IEventStoreContext
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<EventDelivery> Deliveries => Set<EventDelivery>();
    public DbSet<DeadLetter> DeadLetters => Set<DeadLetter>();
    public DbSet<EventNode> Nodes => Set<EventNode>();
}
```

Then register the context with `AddDbContextFactory` and wire up the events:

```csharp
using Acme.Shop; // the root namespace of the project, where the generated methods live

builder.Services.AddDbContextFactory<ShopContext>(options => options.UseNpgsql(connectionString));

builder.Services
    .AddPlugboardEvents<ShopContext>()
    .AddEvents();
```

`AddEvents()` is generated for your project. It registers the publishing contexts and `[Subscribe]` methods it finds
there. A library can offer its own registration as a [module](https://github.com/Nouwan/Plugboard/blob/main/docs/events-reference.md#modules).

## Define an event

```csharp
[Event("order.placed")]
public sealed record OrderPlaced(int OrderId);
```

The name is what is stored, so keep it unique and do not change it while there are deliveries or dead letters of the event.

## Publish

Give the entity an `EventOutbox` and publish on it. The deliveries are stored when the context saves, together
with the entity.

```csharp
public sealed class Order : IHaveEventOutbox
{
    public int Id { get; init; }

    public EventOutbox Events { get; } = new();

    public static Order Place(int id)
    {
        var order = new Order { Id = id };
        order.Events.Publish(new OrderPlaced(id));
        return order;
    }
}
```

```csharp
context.Orders.Add(Order.Place(1));
await context.SaveChangesAsync(ct); // stores the order and the deliveries together, then queues the deliveries
```

Inside a transaction of your own the handlers start after the commit. No entity at hand? Inject `EventPublisher` and
call `PublishAsync`. Both have rules worth knowing: see [publishing](https://github.com/Nouwan/Plugboard/blob/main/docs/events-reference.md#publishing).

## Subscribe

Subscriptions are made in a `static void` method marked with `[Subscribe]`. Every subscription has a unique name and
gets its own delivery of the event, independent of the others.

```csharp
public static class OrderSubscriptions
{
    [Subscribe]
    public static void Subscribe(SubscriptionsBuilder events)
    {
        events.Subscribe("send-confirmation", SendConfirmationAsync);

        events.Subscribe("refresh-dashboard", static (OrderPlaced placed, Dashboard dashboard) => dashboard.RefreshAsync())
            .NotDurable();
    }

    private static Task SendConfirmationAsync(OrderPlaced placed, SubscriptionContext context, IMailer mailer, CancellationToken ct) =>
        mailer.SendAsync(placed.OrderId, idempotencyKey: context.EventId, ct);
}
```

A handler returns `Task` and takes the event first. After that it can take a `SubscriptionContext`, a
`CancellationToken` and any service from DI.

| Setting                    | Default                            | Meaning                                                    |
|----------------------------|------------------------------------|------------------------------------------------------------|
| `.WithMaxDuration(time)`   | 30 seconds                         | The handler's `CancellationToken` is cancelled after this  |
| `.WithMaxAttempts(count)`  | 5                                  | Durable only: dead-lettered after this many attempts       |
| `.WithWorkers(count)`      | `PlugboardEventsOptions.Concurrency` | How many deliveries are handled at the same time          |
| `.NotDurable()`            | durable                            | Keep the deliveries in memory only                         |

## Delivery

A subscription is **durable** unless you say otherwise: the delivery stays in the database until the handler succeeded.
A failed attempt is retried with a growing delay, and after `MaxAttempts` the delivery moves to the `BaseFx_DeadLetters` table.
When a node stops or crashes another node takes over its deliveries.

**A handler can run more than once for the same delivery, so make handlers idempotent.** `SubscriptionContext.EventId`
is the same on every attempt. Deliveries are not handled in order.

`.NotDurable()` keeps the delivery in memory only: the handler runs at most once and the delivery is lost when the node
stops first. Use it for work that may be skipped, such as refreshing a cache.

The exact rules are in the [reference](https://github.com/Nouwan/Plugboard/blob/main/docs/events-reference.md#subscriptions).

## Diagnostics

| Id      | Source   | Message                                                                                                         |
|---------|----------|-----------------------------------------------------------------------------------------------------------------|
| `PB201` | analyzer | `[Subscribe]` method is not a `public`/`internal`, non-generic `static void` taking a `SubscriptionsBuilder`     |
| `PB203` | analyzer | Two events in the same assembly share a name                                                                    |
| `PB204` | analyzer | `[Event]` type is generic or abstract                                                                           |
| `PB205` | analyzer | Handler does not return `Task`, does not start with an `[Event]` parameter, or has a parameter that cannot be resolved |

## More

- [Reference](https://github.com/Nouwan/Plugboard/blob/main/docs/events-reference.md): modules, transactions, retries, dead letters, options and flow charts
- [Interactive explainer](https://github.com/Nouwan/Plugboard/blob/main/docs/event-flow-explainer.html): publish events, crash nodes and watch the tables and queues
  react
