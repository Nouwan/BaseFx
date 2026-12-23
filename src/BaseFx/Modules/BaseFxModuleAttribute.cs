namespace BaseFx;

/// <summary>
/// Marks this assembly as a module registration methods that the BaseFx packages generate become public.
/// </summary>
/// <param name="name">Overwrite the name of the module which defaults to the last part of the assembly name</param>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class BaseFxModuleAttribute(string? name = null) : Attribute
{
    public string? Name { get; } = name;
}