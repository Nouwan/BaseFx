using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace BaseFx.CodeAnalysis.Testing;

/// <summary>Tests Roslyn analyzers and source generators.</summary>
public static class RoslynAssert
{
    /// <summary>Asserts that an analyzer reports the expected diagnostics.</summary>
    /// <typeparam name="TAnalyzer">The analyzer to test.</typeparam>
    /// <param name="markedSource">The C# code to analyze, with each expected diagnostic marked as <c>{|ID:code|}</c>.</param>
    public static Task DiagnosticsAsync<TAnalyzer>(string markedSource)
        where TAnalyzer : DiagnosticAnalyzer, new() =>
        DiagnosticsAsync<TAnalyzer>(markedSource, new RoslynAssertOptions());

    /// <summary>Asserts that an analyzer reports the expected diagnostics.</summary>
    /// <typeparam name="TAnalyzer">The analyzer to test.</typeparam>
    /// <param name="markedSource">The C# code to analyze, with each expected diagnostic marked as <c>{|ID:code|}</c>.</param>
    /// <param name="options">The project that the analyzer runs in.</param>
    public static async Task DiagnosticsAsync<TAnalyzer>(string markedSource, RoslynAssertOptions options)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var analyzer = new TAnalyzer();
        var source = new MarkedSource(markedSource);
        CSharpCompilation compilation = TestCompilation.Create(source.Code, options);
        Expect.Compiles(compilation, "The source does not compile without warnings");

        ImmutableArray<Diagnostic> diagnostics = await EnableAllRules(compilation, analyzer)
            .WithAnalyzers([analyzer], new AnalyzerOptions(options.AdditionalTexts, new BuildProperties(options.BuildProperties)))
            .GetAnalyzerDiagnosticsAsync();

        ExpectDiagnostics(source, diagnostics);
    }

    /// <summary>Asserts that a source generator creates the expected files.</summary>
    /// <typeparam name="TGenerator">The source generator to test.</typeparam>
    /// <param name="source">The C# code to run the generator on, with each expected diagnostic marked as <c>{|ID:code|}</c>.</param>
    /// <param name="expectedFiles">The files that the generator should create.</param>
    public static void GeneratedFiles<TGenerator>(string source, params GeneratedFile[] expectedFiles)
        where TGenerator : IIncrementalGenerator, new() =>
        GeneratedFiles<TGenerator>(source, new RoslynAssertOptions(), expectedFiles);

    /// <summary>Asserts that a source generator creates the expected files.</summary>
    /// <typeparam name="TGenerator">The source generator to test.</typeparam>
    /// <param name="source">The C# code to run the generator on, with each expected diagnostic marked as <c>{|ID:code|}</c>.</param>
    /// <param name="options">The project that the generator runs in.</param>
    /// <param name="expectedFiles">The files that the generator should create.</param>
    public static void GeneratedFiles<TGenerator>(string source, RoslynAssertOptions options, params GeneratedFile[] expectedFiles)
        where TGenerator : IIncrementalGenerator, new()
    {
        var markedSource = new MarkedSource(source);
        CSharpCompilation compilation = TestCompilation.Create(markedSource.Code, options);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
                [new TGenerator().AsSourceGenerator()],
                options.AdditionalTexts,
                options.ParseOptions,
                new BuildProperties(options.BuildProperties),
                new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true))
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> diagnostics);

        ExpectDiagnostics(markedSource, diagnostics.RemoveAll(static diagnostic => diagnostic.IsSuppressed));
        ImmutableArray<GeneratedSourceResult> generatedFiles = driver.GetRunResult().Results.Single().GeneratedSources;
        Expect.Compiles(output, "The source with the generated files does not compile without warnings", generatedFiles);
        Expect.SameFiles(expectedFiles, generatedFiles);

        if (options.RequireCacheableOutput)
        {
            ExpectCachedOutput(driver, compilation);
        }
    }

    private static CSharpCompilation EnableAllRules(CSharpCompilation compilation, DiagnosticAnalyzer analyzer)
    {
        var enabledRules = analyzer.SupportedDiagnostics
            .Where(static rule => !rule.IsEnabledByDefault)
            .ToImmutableDictionary(static rule => rule.Id, static _ => ReportDiagnostic.Warn);

        return compilation.WithOptions(compilation.Options.WithSpecificDiagnosticOptions(enabledRules));
    }

    private static void ExpectDiagnostics(MarkedSource source, ImmutableArray<Diagnostic> diagnostics)
    {
        Expect.NoDiagnostics(diagnostics.Where(static diagnostic => !MarkedSource.Contains(diagnostic)), "Diagnostics were reported outside the source");
        source.ExpectDiagnostics(diagnostics.Where(MarkedSource.Contains));
    }

    private static void ExpectCachedOutput(GeneratorDriver driver, CSharpCompilation compilation)
    {
        bool isCached = driver.RunGenerators(AddUnrelatedComments(compilation)).GetRunResult().Results.Single()
            .TrackedOutputSteps.SelectMany(static steps => steps.Value)
            .SelectMany(static step => step.Outputs)
            .All(static output => output.Reason == IncrementalStepRunReason.Cached);

        if (!isCached)
        {
            throw new RoslynAssertException("The output is generated again after an unrelated edit.");
        }
    }

    private static CSharpCompilation AddUnrelatedComments(CSharpCompilation compilation) =>
        compilation.SyntaxTrees.Aggregate(compilation, static (edited, source) => edited.ReplaceSyntaxTree(source, AddUnrelatedComment(source)));

    private static SyntaxTree AddUnrelatedComment(SyntaxTree source) =>
        source.WithChangedText(SourceText.From($"{source}\n// Unrelated"));
}