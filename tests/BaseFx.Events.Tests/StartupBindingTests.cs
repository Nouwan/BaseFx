using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace BaseFx.Events.Tests;

internal sealed class StartupBindingTests
{
    private const string Confirmation = "send-confirmation";

    private static Task InvokeAsync(SubscriptionBuilder subscription, SubscriptionContext context, IServiceProvider services, CancellationToken ct)
    {
        var delivery = EventDelivery.Create(EventEnvelope.Create(new OrderPlaced(1)), Confirmation, DateTimeOffset.UnixEpoch);
        return subscription.Invoke(delivery, context, services, ct);
    }

    [Test]
    public async Task Register_WithEveryKindOfParameter_ShouldPassThemToHandler()
    {
        // Arrange
        object?[] received = [];
        var handled = new Handled<OrderPlaced>();
        var context = new SubscriptionContext(Guid.NewGuid(), DateTimeOffset.UnixEpoch, 1);
        await using ServiceProvider services = new ServiceCollection().AddSingleton(handled).BuildServiceProvider();
        using var cancellation = new CancellationTokenSource();
        SubscriptionBuilder subscription = SubscriptionServices.Register(new SubscriptionsBuilder(), Confirmation,
            (OrderPlaced placed, CancellationToken ct, Handled<OrderPlaced> service, SubscriptionContext subscriptionContext) =>
            {
                received = [placed, ct, service, subscriptionContext];
                return Task.CompletedTask;
            });

        // Act
        await InvokeAsync(subscription, context, services, cancellation.Token);

        // Assert
        Assert.That(subscription.EventName, Is.EqualTo("order.placed"));
        Assert.That(received, Is.EqualTo(new object[] { new OrderPlaced(1), cancellation.Token, handled, context }));
    }

    [Test]
    public async Task Register_WithThrowingHandler_ShouldThrowOriginalException()
    {
        // Arrange
        var context = new SubscriptionContext(Guid.NewGuid(), DateTimeOffset.UnixEpoch, 1);
        await using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        SubscriptionBuilder subscription = SubscriptionServices.Register(new SubscriptionsBuilder(), Confirmation, Task (OrderPlaced _) => throw new TimeoutException());

        // Act
        Task Invoke() => InvokeAsync(subscription, context, services, CancellationToken.None);

        // Assert
        Assert.That(Invoke, Throws.TypeOf<TimeoutException>());
    }

    [Test]
    public void Register_WithInvalidHandler_ShouldThrow()
    {
        // Arrange
        Delegate[] handlers =
        [
            static () => Task.CompletedTask,
            static (string _) => Task.CompletedTask,
            static (OrderPlaced _) => { },
        ];

        foreach (Delegate handler in handlers)
        {
            // Act
            void Register() => SubscriptionServices.Register(new SubscriptionsBuilder(), Confirmation, handler);

            // Assert
            Assert.That(Register, Throws.ArgumentException.With.Message.Contains(Confirmation));
        }
    }
}