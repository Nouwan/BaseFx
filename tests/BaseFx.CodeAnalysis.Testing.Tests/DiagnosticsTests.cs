using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace BaseFx.CodeAnalysis.Testing.Tests;

internal sealed class DiagnosticsTests
{
    [TestCase("public class Order;")]
    [TestCase("public class {|T1:lowerCase|};")]
    [TestCase("public class {|T1,T2:lower_case|};")]
    [TestCase("public class {|T2,T1:lower_case|};", TestName = "DiagnosticsAsync_WithIdsMarkedInOtherOrder_ShouldPass")]
    [TestCase("public class {|T1:firstOrder|};\r\npublic class {|T1:secondOrder|};")]
    public void DiagnosticsAsync_WithMarkedDiagnostics_ShouldPass(string source) =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>(source), Throws.Nothing);

    [TestCase("public class lowerCase;", "unexpected: Source.cs(1,14,1,23): T1: Lowercase", TestName = "DiagnosticsAsync_WithUnmarkedDiagnostic_ShouldThrow")]
    [TestCase("public class {|T1:Order|};", "missing:    Source.cs(1,14,1,19): T1", TestName = "DiagnosticsAsync_WithMarkerButNoDiagnostic_ShouldThrow")]
    [TestCase("public class {|T1,T1:lowerCase|};", "missing:    Source.cs(1,14,1,23): T1", TestName = "DiagnosticsAsync_WithDiagnosticMarkedTwice_ShouldThrow")]
    [TestCase("public class {|T1:lower_case|};", "unexpected: Source.cs(1,14,1,24): T2: Underscore", TestName = "DiagnosticsAsync_WithOneOfTwoIds_ShouldThrow")]
    [TestCase("public class {|T1:firstOrder|};\npublic class secondOrder;", "unexpected: Source.cs(2,14,2,25): T1: Lowercase", TestName = "DiagnosticsAsync_WithOneOfTwoLines_ShouldThrow")]
    public void DiagnosticsAsync_WithOneDifference_ShouldThrow(string source, string difference) =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>(source),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo($"The reported diagnostics are not the expected ones\n  {difference}"));

    [TestCase("public class {|T2:lowerCase|};", "Source.cs(1,14,1,23): T2", TestName = "DiagnosticsAsync_WithOtherId_ShouldThrow")]
    [TestCase("public {|T1:class lowerCase|};", "Source.cs(1,8,1,23): T1", TestName = "DiagnosticsAsync_WithOtherStart_ShouldThrow")]
    [TestCase("public class {|T1:lower|}Case;", "Source.cs(1,14,1,19): T1", TestName = "DiagnosticsAsync_WithOtherEnd_ShouldThrow")]
    public void DiagnosticsAsync_WithOtherMarker_ShouldThrow(string source, string missing) =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>(source),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The reported diagnostics are not the expected ones\n" +
                $"  missing:    {missing}\n" +
                "  unexpected: Source.cs(1,14,1,23): T1: Lowercase"));

    [Test]
    public void DiagnosticsAsync_WithSourceThatDoesNotCompile_ShouldThrow() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public class Order : Missing;"),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The source does not compile without warnings:\n" +
                "Source.cs(1,22): error CS0246: The type or namespace name 'Missing' could not be found (are you missing a using directive or an assembly reference?)"));

    [Test]
    public void DiagnosticsAsync_WithWarningOfNewerCSharpVersion_ShouldThrow() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public class order;"),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "The source does not compile without warnings:\n" +
                "Source.cs(1,14): warning CS8981: The type name 'order' only contains lower-cased ascii characters. Such names may become reserved for the language."));

    [Test]
    public void DiagnosticsAsync_WithAnalyzerThatThrows_ShouldThrow() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<ThrowingAnalyzer>("public class Order;"),
            Throws.TypeOf<RoslynAssertException>().With.Message.StartsWith(
                "Diagnostics were reported outside the source:\n" +
                $"warning AD0001: Analyzer '{typeof(ThrowingAnalyzer)}' threw an exception of type 'System.InvalidOperationException' with message 'Broken analyzer'."));

    [Test]
    public void DiagnosticsAsync_WithTypeFromTestProjectReference_ShouldCompile() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public class Order : NUnit.Framework.TestAttribute;"), Throws.Nothing);

    [Test]
    public void DiagnosticsAsync_WithAdditionalSource_ShouldCompileWithIt()
    {
        var options = new RoslynAssertOptions { AdditionalSources = ["public class Entity;"] };

        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public class {|T1:orderLine|} : Entity;", options), Throws.Nothing);
    }

    [Test]
    public void DiagnosticsAsync_WithDiagnosticInAdditionalSource_ShouldThrow()
    {
        var options = new RoslynAssertOptions { AdditionalSources = ["public class baseEntity;"] };

        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public class Order;", options),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                "Diagnostics were reported outside the source:\n" +
                "AdditionalSource1.cs(1,14): warning T1: Lowercase"));
    }

    [Test]
    public void DiagnosticsAsync_WithParseOptions_ShouldParseWithThem()
    {
        var options = new RoslynAssertOptions { ParseOptions = CSharpParseOptions.Default.WithPreprocessorSymbols("SHOP") };

        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("""
            #if SHOP
            public class {|T1:orderLine|};
            #endif
            """, options), Throws.Nothing);
    }

    [Test]
    public void DiagnosticsAsync_WithAdditionalFile_ShouldHandItToTheAnalyzer()
    {
        var options = new RoslynAssertOptions { AdditionalFiles = [new AdditionalFile("forbidden.txt", "Order")] };

        Assert.That(() => RoslynAssert.DiagnosticsAsync<ForbiddenNameAnalyzer>("public class {|T4:Order|};", options), Throws.Nothing);
    }

    [Test]
    public void DiagnosticsAsync_WithBuildProperty_ShouldHandItToTheAnalyzer()
    {
        var options = new RoslynAssertOptions
        {
            BuildProperties = { ["ForbiddenName"] = "Order" }
        };

        Assert.That(() => RoslynAssert.DiagnosticsAsync<ForbiddenNameAnalyzer>("public class {|T4:Order|};", options), Throws.Nothing);
    }

    [Test]
    public void DiagnosticsAsync_WithRuleThatIsOffByDefault_ShouldReport() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<OffByDefaultAnalyzer>("public class {|T6:Order|};"), Throws.Nothing);

    [Test]
    public void DiagnosticsAsync_WithMultiLineAndEmptyMarker_ShouldPass() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<DeclarationAnalyzer>("{|T7:public class Order\n{\n}|}{|T8:|}\n"), Throws.Nothing);

    [TestCase("public class {|T1, T2:lower_case|};", 1, TestName = "DiagnosticsAsync_WithSpaceInMarker_ShouldThrow")]
    [TestCase("public class {|T1,:lowerCase|};", 1, TestName = "DiagnosticsAsync_WithEmptyIdInMarker_ShouldThrow")]
    [TestCase("public class Order;\npublic class {|T1:lowerCase;", 2, TestName = "DiagnosticsAsync_WithMarkerThatIsNotClosed_ShouldThrow")]
    [TestCase("public class Order;\npublic class {T1:lowerCase|};", 2, TestName = "DiagnosticsAsync_WithMarkerThatIsNotOpened_ShouldThrow")]
    [TestCase("{|T7:public class {|T1:lowerCase|};|}", 1, TestName = "DiagnosticsAsync_WithNestedMarker_ShouldThrow")]
    public void DiagnosticsAsync_WithInvalidMarker_ShouldThrow(string source, int line) =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>(source),
            Throws.TypeOf<RoslynAssertException>().With.Message.EqualTo(
                $"The marker at line {line} is nested or not written as {{|ID:code|}} or {{|ID1,ID2:code|}}."));

    [Test]
    public void DiagnosticsAsync_WithTopLevelStatements_ShouldCompile() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("System.Console.WriteLine();\n\npublic class {|T1:orderLine|};"), Throws.Nothing);

    [Test]
    public void DiagnosticsAsync_WithUnsafeCode_ShouldCompile() =>
        Assert.That(() => RoslynAssert.DiagnosticsAsync<TypeNameAnalyzer>("public unsafe delegate void {|T1:orderHandler|}(int* id);"), Throws.Nothing);

    private sealed class TypeNameAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Lowercase = new("T1", "Lowercase", "Lowercase", "Test", DiagnosticSeverity.Warning, true);
        private static readonly DiagnosticDescriptor Underscore = new("T2", "Underscore", "Underscore", "Test", DiagnosticSeverity.Warning, true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Lowercase, Underscore];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSymbolAction(static symbol => Analyze(symbol), SymbolKind.NamedType);
        }

        private static void Analyze(SymbolAnalysisContext context)
        {
            if (context.Symbol.Name.Contains('_'))
            {
                context.ReportDiagnostic(Diagnostic.Create(Underscore, context.Symbol.Locations[0]));
            }

            if (char.IsLower(context.Symbol.Name[0]))
            {
                context.ReportDiagnostic(Diagnostic.Create(Lowercase, context.Symbol.Locations[0]));
            }
        }
    }

    private sealed class ForbiddenNameAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Forbidden = new("T4", "Forbidden", "Forbidden", "Test", DiagnosticSeverity.Warning, true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Forbidden];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSymbolAction(static symbol => Analyze(symbol), SymbolKind.NamedType);
        }

        private static void Analyze(SymbolAnalysisContext context)
        {
            if (IsForbidden(context.Symbol.Name, context.Options))
            {
                context.ReportDiagnostic(Diagnostic.Create(Forbidden, context.Symbol.Locations[0]));
            }
        }

        private static bool IsForbidden(string name, AnalyzerOptions options) =>
            options.AdditionalFiles.Any(file => (file.Path == "forbidden.txt") && (file.GetText()?.ToString() == name))
            || (options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue("build_property.ForbiddenName", out string? forbidden) && (forbidden == name));
    }

    private sealed class ThrowingAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Rule = new("T3", "Rule", "Rule", "Test", DiagnosticSeverity.Warning, true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSymbolAction(static _ => throw new InvalidOperationException("Broken analyzer"), SymbolKind.NamedType);
        }
    }

    private sealed class OffByDefaultAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Rule = new("T6", "Rule", "Rule", "Test", DiagnosticSeverity.Warning, false);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSymbolAction(static symbol => symbol.ReportDiagnostic(Diagnostic.Create(Rule, symbol.Symbol.Locations[0])), SymbolKind.NamedType);
        }
    }

    private sealed class DeclarationAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Declaration = new("T7", "Declaration", "Declaration", "Test", DiagnosticSeverity.Warning, true);
        private static readonly DiagnosticDescriptor End = new("T8", "End", "End", "Test", DiagnosticSeverity.Warning, true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Declaration, End];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSyntaxNodeAction(static node => Analyze(node), SyntaxKind.ClassDeclaration);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            var end = new TextSpan(context.Node.Span.End, length: 0);

            context.ReportDiagnostic(Diagnostic.Create(Declaration, context.Node.GetLocation()));
            context.ReportDiagnostic(Diagnostic.Create(End, Location.Create(context.Node.SyntaxTree, end)));
        }
    }
}