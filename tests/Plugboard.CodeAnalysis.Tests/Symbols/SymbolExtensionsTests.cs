using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Plugboard.CodeAnalysis.Tests;

internal sealed class SymbolExtensionsTests
{
    private const string Source = """
        namespace Shop;

        [System.Obsolete]
        public class Order
        {
            public void Ship() { }
        }
        """;

    private static readonly CSharpCompilation Compilation = CSharpCompilation.Create("Shop",
        [CSharpSyntaxTree.ParseText(Source)],
        [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);

    private static INamedTypeSymbol Order => Compilation.GetTypeByMetadataName("Shop.Order")!;

    private static IMethodSymbol Ship => Order.GetMembers("Ship").OfType<IMethodSymbol>().Single();

    private static INamedTypeSymbol Obsolete => Compilation.GetTypeByMetadataName("System.ObsoleteAttribute")!;

    [Test]
    public void Location_WithTypeDeclaredInSource_ShouldPointAtItsName()
    {
        // Arrange
        INamedTypeSymbol order = Order;

        // Act
        Location location = order.Location;

        // Assert
        Assert.That(location.IsInSource, Is.True);
        Assert.That(location.SourceTree!.GetText().ToString(location.SourceSpan), Is.EqualTo("Order"));
    }

    [Test]
    public void FindAttribute_WithAttributeOnSymbol_ShouldReturnIt()
    {
        // Arrange
        INamedTypeSymbol order = Order;

        // Act
        AttributeData? attribute = order.FindAttribute(Obsolete);

        // Assert
        Assert.That(attribute?.AttributeClass?.Name, Is.EqualTo("ObsoleteAttribute"));
    }

    [Test]
    public void FindAttribute_WithoutAttributeOnSymbol_ShouldReturnNull()
    {
        // Arrange
        IMethodSymbol ship = Ship;

        // Act
        AttributeData? attribute = ship.FindAttribute(Obsolete);

        // Assert
        Assert.That(attribute, Is.Null);
    }

    [Test]
    public void FullyQualifiedName_WithType_ShouldIncludeGlobalAndNamespace()
    {
        // Arrange
        INamedTypeSymbol order = Order;

        // Act
        string name = order.FullyQualifiedName;

        // Assert
        Assert.That(name, Is.EqualTo("global::Shop.Order"));
    }

    [Test]
    public void FullyQualifiedName_WithMethod_ShouldIncludeContainingType()
    {
        // Arrange
        IMethodSymbol ship = Ship;

        // Act
        string name = ship.FullyQualifiedName;

        // Assert
        Assert.That(name, Is.EqualTo("global::Shop.Order.Ship"));
    }
}