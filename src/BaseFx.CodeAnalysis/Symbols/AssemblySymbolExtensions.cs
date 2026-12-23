using Microsoft.CodeAnalysis;

namespace BaseFx.CodeAnalysis;

public static class AssemblySymbolExtensions
{
    private const string ModuleAttributeName = "BaseFx.BaseFxModuleAttribute";

    private static AttributeData? FindModuleAttribute(IAssemblySymbol assembly) => assembly.GetAttributes()
        .FirstOrDefault(static attribute => attribute.AttributeClass?.ToDisplayString() == ModuleAttributeName);

    extension(IAssemblySymbol assembly)
    {
        public bool IsModule => FindModuleAttribute(assembly) is not null;

        public string ModuleName
        {
            get
            {
                string name = FindModuleAttribute(assembly)?.ConstructorArguments is [{ Value: string custom }]
                    ? custom
                    : assembly.Name.Split('.').Last();

                return new string([.. name.Where(static character => char.IsLetterOrDigit(character) || (character == '_'))]);
            }
        }
    }
}