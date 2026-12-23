using Microsoft.CodeAnalysis;

namespace BaseFx.CodeAnalysis;

public static class NamedTypeSymbolExtensions
{
    extension(INamedTypeSymbol type)
    {
        public string FullyQualifiedName => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }
}