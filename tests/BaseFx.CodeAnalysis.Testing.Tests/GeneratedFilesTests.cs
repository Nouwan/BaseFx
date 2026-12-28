using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace BaseFx.CodeAnalysis.Testing.Tests;

internal sealed class GeneratedFilesTests
{
    private const string Order = "public partial class Order;";

    private static readonly DiagnosticDescriptor Rule = new("T5", "Rule", "Rule", "Test", DiagnosticSeverity.Warning, true);

    private static readonly GeneratedFile OrderFile = new("Order.g.cs", "partial class Order\n{\n}");

    [Test]
    public void GeneratedFiles_WithExpectedFile_ShouldPass() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>(Order, OrderFile), Throws.Nothing);

    [Test]
    public void GeneratedFiles_WithNothingToGenerate_ShouldPass() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>("public struct Order;"), Throws.Nothing);

    [Test]
    public void GeneratedFiles_WithOtherLineEndings_ShouldPass()
    {
        var expected = new GeneratedFile("Order.g.cs", "partial class Order\r\n{\r\n}");

        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>(Order, expected), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithTypeFromTestProjectReference_ShouldCompile() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>(
            "public partial class Order : NUnit.Framework.TestAttribute;", OrderFile), Throws.Nothing);

    [Test]
    public void GeneratedFiles_WithBuildProperty_ShouldHandItToTheGenerator()
    {
        var expected = new GeneratedFile("Property.g.cs", "// Shop");
        var options = new RoslynAssertOptions
        {
            BuildProperties = { ["RootNamespace"] = "Shop" }
        };

        Assert.That(() => RoslynAssert.GeneratedFiles<PropertyGenerator>(Order, options, expected), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithOtherText_ShouldThrowWithFirstDifference()
    {
        var expected = new GeneratedFile("Order.g.cs", "partial class Order\n{ }");

        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>(Order, expected),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo("""
                Generated file 'Order.g.cs' differs at line 2
                  expected: { }
                  actual:   {

                Full generated file:
                partial class Order
                {
                }
                """.ReplaceLineEndings("\n")));
    }

    [Test]
    public void GeneratedFiles_WithUnexpectedFile_ShouldThrow() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>(Order),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The generated files are not the expected ones\n" +
                "  unexpected: Order.g.cs"));

    [Test]
    public void GeneratedFiles_WithMissingFile_ShouldThrow() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>("public struct Order;", OrderFile),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The generated files are not the expected ones\n" +
                "  missing:    Order.g.cs"));

    [Test]
    public void GeneratedFiles_WithOutputThatDoesNotCompile_ShouldThrow() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>("public class Order;", OrderFile),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The source with the generated files does not compile without warnings:\n" +
                "Source.cs(1,14): error CS0260: Missing partial modifier on declaration of type 'Order'; another partial declaration of this type exists"));

    [Test]
    public void GeneratedFiles_WithGeneratorThatThrows_ShouldThrow() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<ThrowingGenerator>(Order),
            Throws.TypeOf<RoslynAssertException>().With.Message.StartsWith(
                "Diagnostics were reported outside the source:\n" +
                "warning CS8785: Generator 'ThrowingGenerator' failed to generate source. It will not contribute to the output and compilation errors may occur as a result. " +
                "Exception was of type 'InvalidOperationException' with message 'Broken generator'."));

    [Test]
    public void GeneratedFiles_WithSyntaxNodeInTheModel_ShouldThrow() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<UncachedGenerator>(Order, OrderFile),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The output is generated again after an unrelated edit."));

    [Test]
    public void GeneratedFiles_WithoutRequireCacheableOutput_ShouldAcceptUncachedOutput()
    {
        var options = new RoslynAssertOptions { RequireCacheableOutput = false };

        Assert.That(() => RoslynAssert.GeneratedFiles<UncachedGenerator>(Order, options, OrderFile), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithAdditionalSource_ShouldCompileWithIt()
    {
        var options = new RoslynAssertOptions { AdditionalSources = ["public class Entity;"] };

        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>("public partial class Order : Entity;", options, OrderFile), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithParseOptions_ShouldParseWithThem()
    {
        var options = new RoslynAssertOptions { ParseOptions = CSharpParseOptions.Default.WithPreprocessorSymbols("SHOP") };

        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>("""
            #if SHOP
            public partial class Order;
            #endif
            """, options, OrderFile), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithAdditionalFile_ShouldHandItToTheGenerator()
    {
        var expected = new GeneratedFile("orders.g.cs", "// Shop");
        var options = new RoslynAssertOptions { AdditionalFiles = [new AdditionalFile("orders.txt", "Shop")] };

        Assert.That(() => RoslynAssert.GeneratedFiles<TextFileGenerator>(string.Empty, options, expected), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithMarkedDiagnostic_ShouldPass() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<ReportingGenerator>("public class {|T5:Order|};"), Throws.Nothing);

    [Test]
    public void GeneratedFiles_WithMarkedDiagnosticOnSyntaxNode_ShouldPass()
    {
        var options = new RoslynAssertOptions { RequireCacheableOutput = false };

        Assert.That(() => RoslynAssert.GeneratedFiles<SyntaxReportingGenerator>("public class {|T5:Order|};", options), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithUnmarkedDiagnostic_ShouldThrow() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<ReportingGenerator>("public class Order;"),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The reported diagnostics are not the expected ones\n" +
                "  unexpected: Source.cs(1,14,1,19): T5: Rule"));

    [Test]
    public void GeneratedFiles_WithDiagnosticInAdditionalFile_ShouldThrow()
    {
        var options = new RoslynAssertOptions { AdditionalFiles = [new AdditionalFile("orders.txt", "Shop")] };

        Assert.That(() => RoslynAssert.GeneratedFiles<TextFileReportingGenerator>(string.Empty, options),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "Diagnostics were reported outside the source:\n" +
                "orders.txt(1,1): warning T5: Rule"));
    }

    [Test]
    public void GeneratedFiles_WithSuppressedDiagnostic_ShouldPass()
    {
        var options = new RoslynAssertOptions { RequireCacheableOutput = false };

        Assert.That(() => RoslynAssert.GeneratedFiles<SyntaxReportingGenerator>("""
            #pragma warning disable T5
            public class Order;
            """, options), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithSeveralFiles_ShouldPass()
    {
        var options = new RoslynAssertOptions
        {
            AdditionalFiles = [new AdditionalFile("orders.txt", "Shop"), new AdditionalFile("customers.txt", "People")]
        };

        Assert.That(() => RoslynAssert.GeneratedFiles<TextFileGenerator>(string.Empty, options,
            new GeneratedFile("customers.g.cs", "// People"),
            new GeneratedFile("orders.g.cs", "// Shop")), Throws.Nothing);
    }

    [TestCase("partial class Order\n{", 3, "<end of file>", "}", TestName = "GeneratedFiles_WithShorterExpectedFile_ShouldThrow")]
    [TestCase("partial class Order\n{\n}\n// End", 4, "// End", "<end of file>", TestName = "GeneratedFiles_WithLongerExpectedFile_ShouldThrow")]
    public void GeneratedFiles_WithOtherLength_ShouldThrow(string content, int line, string expected, string actual) =>
        Assert.That(() => RoslynAssert.GeneratedFiles<PartialGenerator>(Order, new GeneratedFile("Order.g.cs", content)),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo($$"""
                Generated file 'Order.g.cs' differs at line {{line}}
                  expected: {{expected}}
                  actual:   {{actual}}

                Full generated file:
                partial class Order
                {
                }
                """.ReplaceLineEndings("\n")));

    [Test]
    public void GeneratedFiles_WithPostInitializationOutput_ShouldIgnoreTheEmbeddedAttribute() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<AttributeGenerator>(string.Empty,
            new GeneratedFile("ShopAttribute.g.cs", "internal sealed class ShopAttribute : System.Attribute;")), Throws.Nothing);

    [Test]
    public void GeneratedFiles_WithErrorInGeneratedFile_ShouldThrowWithThatFile() =>
        Assert.That(() => RoslynAssert.GeneratedFiles<BrokenGenerator>(Order, OrderFile),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo($$"""
                The source with the generated files does not compile without warnings:
                {{Path.Combine(typeof(BrokenGenerator).Assembly.GetName().Name!, typeof(BrokenGenerator).FullName!, "Order.g.cs")}}(1,30): error CS0246: The type or namespace name 'Missing' could not be found (are you missing a using directive or an assembly reference?)

                Full generated file 'Order.g.cs':
                partial class Order { public Missing? Line; }
                """.ReplaceLineEndings("\n")));

    [Test]
    public void GeneratedFiles_WithOutputBasedOnAllClasses_ShouldPass()
    {
        var options = new RoslynAssertOptions { AdditionalSources = ["public class Customer;"] };

        Assert.That(() => RoslynAssert.GeneratedFiles<AllClassesGenerator>(Order, options,
            new GeneratedFile("Classes.g.cs", "// Order, Customer")), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithSyntaxNodeOfAdditionalSource_ShouldThrow()
    {
        var options = new RoslynAssertOptions { AdditionalSources = [Order] };

        Assert.That(() => RoslynAssert.GeneratedFiles<UncachedGenerator>(string.Empty, options, OrderFile),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The output is generated again after an unrelated edit."));
    }

    [Test]
    public void GeneratedFiles_WithTextOfAdditionalFile_ShouldPass()
    {
        var expected = new GeneratedFile("orders.g.cs", "// Shop");
        var options = new RoslynAssertOptions { AdditionalFiles = [new AdditionalFile("orders.txt", "// Shop")] };

        Assert.That(() => RoslynAssert.GeneratedFiles<TextFileCopyGenerator>(string.Empty, options, expected), Throws.Nothing);
    }

    [Test]
    public void GeneratedFiles_WithNamesOfBuildProperties_ShouldPass()
    {
        var expected = new GeneratedFile("Properties.g.cs", "// build_property.RootNamespace");
        var options = new RoslynAssertOptions
        {
            BuildProperties = { ["RootNamespace"] = "Shop" }
        };

        Assert.That(() => RoslynAssert.GeneratedFiles<PropertyNamesGenerator>(string.Empty, options, expected), Throws.Nothing);
    }

    private sealed class PartialGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                OrderClasses(context).Select(static (order, _) => order.Identifier.Text),
                static (output, name) => output.AddSource($"{name}.g.cs", $"partial class {name}\n{{\n}}"));
    }

    private sealed class UncachedGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                OrderClasses(context),
                static (output, order) => output.AddSource($"{order.Identifier.Text}.g.cs", $"partial class {order.Identifier.Text}\n{{\n}}"));
    }

    private sealed class PropertyGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
                    options.GlobalOptions.TryGetValue("build_property.RootNamespace", out string? value) ? value : "missing"),
                static (output, rootNamespace) => output.AddSource("Property.g.cs", $"// {rootNamespace}"));
    }

    private sealed class TextFileGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.AdditionalTextsProvider.Select(static (file, cancellationToken) =>
                    new GeneratedFile(Path.ChangeExtension(file.Path, ".g.cs"), $"// {file.GetText(cancellationToken)}")),
                static (output, file) => output.AddSource(file.Name, file.Content));
    }

    private sealed class TextFileReportingGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.AdditionalTextsProvider,
                static (output, file) => output.ReportDiagnostic(Diagnostic.Create(Rule, WordAtStart(file.Path, length: 4))));

        private static Location WordAtStart(string path, int length) =>
            Location.Create(path, new TextSpan(0, length), new LinePositionSpan(LinePosition.Zero, new LinePosition(0, length)));
    }

    private sealed class ReportingGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                OrderClasses(context).Select(static (order, _) => (Text: order.Identifier.Span, Lines: order.Identifier.GetLocation().GetLineSpan())),
                static (output, name) => output.ReportDiagnostic(Diagnostic.Create(Rule, Location.Create(name.Lines.Path, name.Text, name.Lines.Span))));
    }

    private sealed class SyntaxReportingGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                OrderClasses(context),
                static (output, order) => output.ReportDiagnostic(Diagnostic.Create(Rule, order.Identifier.GetLocation())));
    }

    private sealed class AttributeGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterPostInitializationOutput(static output =>
            {
                output.AddEmbeddedAttributeDefinition();
                output.AddSource("ShopAttribute.g.cs", "internal sealed class ShopAttribute : System.Attribute;");
            });
    }

    private sealed class BrokenGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterPostInitializationOutput(static output =>
                output.AddSource("Order.g.cs", "partial class Order { public Missing? Line; }"));
    }

    private sealed class AllClassesGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is ClassDeclarationSyntax,
                    static (syntax, _) => ((ClassDeclarationSyntax)syntax.Node).Identifier.Text).Collect(),
                static (output, names) => output.AddSource("Classes.g.cs", $"// {string.Join(", ", names)}"));
    }

    private sealed class TextFileCopyGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.AdditionalTextsProvider,
                static (output, file) => output.AddSource(Path.ChangeExtension(file.Path, ".g.cs"), file.GetText(output.CancellationToken)!));
    }

    private sealed class PropertyNamesGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.AnalyzerConfigOptionsProvider.Select(static (options, _) => string.Join(", ", options.GlobalOptions.Keys)),
                static (output, names) => output.AddSource("Properties.g.cs", $"// {names}"));
    }

    private sealed class ThrowingGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(context.CompilationProvider, static (_, _) => throw new InvalidOperationException("Broken generator"));
    }

    private static IncrementalValuesProvider<ClassDeclarationSyntax> OrderClasses(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ClassDeclarationSyntax { Identifier.Text: "Order" },
            static (syntax, _) => (ClassDeclarationSyntax)syntax.Node);
}