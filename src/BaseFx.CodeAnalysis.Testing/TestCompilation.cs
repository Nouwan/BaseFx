using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BaseFx.CodeAnalysis.Testing;

internal static class TestCompilation
{
    private static readonly ImmutableArray<MetadataReference> References = LoadReferences();

    public static CSharpCompilation Create(string source, RoslynAssertOptions options)
    {
        SyntaxTree sourceTree = CSharpSyntaxTree.ParseText(source, options.ParseOptions, MarkedSource.Path);
        var trees = options.AdditionalSources
            .Select((additionalSource, index) => CSharpSyntaxTree.ParseText(additionalSource, options.ParseOptions, $"AdditionalSource{index + 1}.cs"))
            .Prepend(sourceTree)
            .ToList();
        OutputKind outputKind = trees.Exists(HasTopLevelStatements) ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary;

        return CSharpCompilation.Create("TestProject",
            trees,
            References,
            new CSharpCompilationOptions(outputKind, allowUnsafe: true, warningLevel: int.MaxValue, nullableContextOptions: NullableContextOptions.Enable));
    }

    private static bool HasTopLevelStatements(SyntaxTree tree) => tree.GetRoot().ChildNodes().OfType<GlobalStatementSyntax>().Any();

    private static ImmutableArray<MetadataReference> LoadReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(static path => MetadataReference.CreateFromFile(path))
            .ToImmutableArray<MetadataReference>();
}