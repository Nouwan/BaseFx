using Microsoft.CodeAnalysis;

namespace Plugboard.CodeAnalysis;

public static class NamedTypeSymbolExtensions
{
    extension(INamedTypeSymbol type)
    {
        public string FullyQualifiedName => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }
}