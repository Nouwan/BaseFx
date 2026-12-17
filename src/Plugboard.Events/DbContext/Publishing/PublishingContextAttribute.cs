namespace Plugboard.Events;

/// <summary>
/// A DbContext that publishes events when it saves changes.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PublishingContextAttribute : Attribute;