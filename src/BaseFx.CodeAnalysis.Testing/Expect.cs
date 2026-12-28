using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace BaseFx.CodeAnalysis.Testing;

internal static class Expect
{
    private const string EmbeddedAttributeFile = "Microsoft.CodeAnalysis.EmbeddedAttribute.cs";

    public static void Compiles(Compilation compilation, string failure, params ImmutableArray<GeneratedSourceResult> generatedFiles)
    {
        var problems = compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning).ToList();
        IEnumerable<string> filesWithProblems = generatedFiles
            .Where(file => problems.Exists(problem => problem.Location.SourceTree == file.SyntaxTree))
            .Select(static file => $"\n\nFull generated file '{file.HintName}':\n{file.SourceText}");

        NoDiagnostics(problems, failure, string.Concat(filesWithProblems));
    }

    public static void NoDiagnostics(IEnumerable<Diagnostic> diagnostics, string failure, string details = "")
    {
        string found = string.Join('\n', diagnostics);

        if (found.Length > 0)
        {
            throw new RoslynAssertException($"{failure}:\n{found}{details}");
        }
    }

    public static void SameFiles(GeneratedFile[] expectedFiles, ImmutableArray<GeneratedSourceResult> generatedFiles)
    {
        var expectedNames = expectedFiles.Select(static file => file.Name).ToList();
        var generatedNames = generatedFiles.Select(static file => file.HintName).ToList();
        NoDifferences(
            expectedNames.Except(generatedNames),
            generatedNames.Except(expectedNames).Where(static name => name != EmbeddedAttributeFile),
            "The generated files are not the expected ones");

        foreach (GeneratedFile expected in expectedFiles)
        {
            GeneratedSourceResult generated = generatedFiles.Single(file => file.HintName == expected.Name);
            expected.ExpectContent(generated.SourceText.ToString());
        }
    }

    public static void NoDifferences(IEnumerable<string> missing, IEnumerable<string> unexpected, string failure)
    {
        var differences = missing.Select(static item => $"  missing:    {item}")
            .Concat(unexpected.Select(static item => $"  unexpected: {item}"))
            .ToList();

        if (differences.Count > 0)
        {
            throw new RoslynAssertException($"{failure}\n{string.Join('\n', differences)}");
        }
    }
}