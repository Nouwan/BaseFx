using Microsoft.CodeAnalysis;

namespace BaseFx.CodeAnalysis;

public static class MethodSymbolExtensions
{
    extension(IMethodSymbol method)
    {
        public string FullyQualifiedName => $"{method.ContainingType.FullyQualifiedName}.{method.Name}";
    }
}