using Microsoft.EntityFrameworkCore.Metadata;

namespace Plugboard.Events;

internal static class EventTables
{
    public const string Nodes = "BaseFx_Nodes";

    public const string Deliveries = "BaseFx_Deliveries";
    public const string DeadLetters = "BaseFx_DeadLetters";

    private static readonly Type[] TableTypes = [typeof(EventDelivery), typeof(DeadLetter), typeof(EventNode)];
    internal static bool ContainsTableType(IConventionEntityType entityType) => TableTypes.Contains(entityType.ClrType);

    internal static bool GeneratesId(IConventionProperty property) =>
        property.IsPrimaryKey() && (property.ClrType == typeof(Guid)) && (property.ValueGenerated == ValueGenerated.OnAdd);
}
