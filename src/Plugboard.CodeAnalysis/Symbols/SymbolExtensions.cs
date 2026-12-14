using Microsoft.CodeAnalysis;

namespace Plugboard.CodeAnalysis;

public static class SymbolExtensions
{
    extension(ISymbol symbol)
    {
        public Location Location => symbol.Locations[0];

        public AttributeData? FindAttribute(INamedTypeSymbol attributeType) => symbol.GetAttributes()
            .FirstOrDefault(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType));
    }
}