using System.ComponentModel;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace BaseFx.Events;

[EditorBrowsable(EditorBrowsableState.Never)]
public static class SubscriptionServices
{
    private static object Resolve(Type parameter, SubscriptionContext context, IServiceProvider scope, CancellationToken ct) =>
        parameter == typeof(SubscriptionContext) ? context
        : parameter == typeof(CancellationToken) ? ct
        : scope.GetRequiredService(parameter);

    public static SubscriptionBuilder Register<TEvent>(SubscriptionsBuilder events, string name, Func<TEvent, SubscriptionContext, IServiceProvider, CancellationToken, Task> invoke) =>
        events.Add(new SubscriptionBuilder(name, typeof(TEvent).GetCustomAttribute<EventAttribute>()!.Name,
            (delivery, context, scope, ct) => invoke(delivery.Read<TEvent>(), context, scope, ct)));

    internal static SubscriptionBuilder Register(SubscriptionsBuilder events, string name, Delegate handler)
    {
        MethodInfo invoke = handler.GetType().GetMethod(nameof(Action.Invoke))!;
        Type[] parameters = invoke.GetParameters().Select(static parameter => parameter.ParameterType).ToArray();

        if (invoke.ReturnType != typeof(Task) || parameters.FirstOrDefault()?.GetCustomAttribute<EventAttribute>() is not { } attribute)
        {
            throw new ArgumentException($"The handler of subscription '{name}' must return Task and take an [Event] type as its first parameter.", nameof(handler));
        }

        return events.Add(new SubscriptionBuilder(name, attribute.Name, (delivery, context, scope, ct) =>
        {
            object[] arguments = parameters
                .Skip(1)
                .Select(parameter => Resolve(parameter, context, scope, ct))
                .Prepend(delivery.Read(parameters[0]))
                .ToArray();

            return (Task)invoke.Invoke(handler, BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null)!;
        }));
    }
}