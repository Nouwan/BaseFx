using Microsoft.CodeAnalysis;

namespace Plugboard.CodeAnalysis;

public static class MethodSymbolExtensions
{
    extension(IMethodSymbol method)
    {
        public string FullyQualifiedName => $"{method.ContainingType.FullyQualifiedName}.{method.Name}";
    }
}