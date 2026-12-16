using Plugboard;
using Plugboard.Events;

[assembly: PlugboardModule]

namespace Plugboard.Events.Tests.Warehouse;

[Event("stock.changed")]
public sealed record StockChanged(int Sku);

public static class StockSubscriptions
{
    public const string Audit = "module.stock-audit";

    [Subscribe]
    public static void Subscribe(SubscriptionsBuilder events) =>
        events.Subscribe(Audit, static (StockChanged _) => Task.CompletedTask);
}