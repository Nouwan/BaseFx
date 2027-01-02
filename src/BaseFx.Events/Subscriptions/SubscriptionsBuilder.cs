using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace BaseFx.Events;

[EditorBrowsable(EditorBrowsableState.Never)]
public static class SubscriptionServiceCollectionExtensions
{
    private sealed record EventModuleMarker(Type Module);

    private static void AddSubscriber(IServiceCollection services, SubscriptionBuilder builder)
    {
        if (builder.Durable)
        {
            services.AddSingleton<ISubscriber>(provider => ActivatorUtilities.CreateInstance<DurableSubscriber>(provider, builder));
        }
        else
        {
            services.AddSingleton<ISubscriber>(provider => ActivatorUtilities.CreateInstance<MemorySubscriber>(provider, builder));
        }
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddSubscriptions(this IServiceCollection services, Type module, Action<SubscriptionsBuilder> subscribe)
    {
        if (services.Any(descriptor => descriptor.ImplementationInstance is EventModuleMarker marker && marker.Module == module))
        {
            return services;
        }

        services.AddSingleton(new EventModuleMarker(module));
        var subscriptions = new SubscriptionsBuilder();
        subscribe(subscriptions);

        foreach (SubscriptionBuilder builder in subscriptions.Builders)
        {
            services.AddSingleton(provider => ActivatorUtilities.CreateInstance<Subscription>(provider, builder));
            AddSubscriber(services, builder);
        }

        return services;
    }
}

/// <summary>Subscribes handlers to events.</summary>
public sealed class SubscriptionsBuilder
{
    private readonly List<SubscriptionBuilder> _builders = [];

    internal SubscriptionsBuilder() { }

    internal IReadOnlyList<SubscriptionBuilder> Builders => _builders;

    /// <summary>Subscribes <paramref name="subscriber"/> to event types of its first parameter.</summary>
    public SubscriptionBuilder Subscribe(string name, Delegate subscriber) => SubscriptionServices.Register(this, name, subscriber);

    internal SubscriptionBuilder Add(SubscriptionBuilder builder)
    {
        _builders.Add(builder);
        return builder;
    }
}