using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace BaseFx.CodeAnalysis.Testing;

/// <summary>Describes the project that an analyzer or source generator runs in.</summary>
public sealed class RoslynAssertOptions
{
    /// <summary>Gets the C# code of the other source files in the project.</summary>
    public IReadOnlyCollection<string> AdditionalSources { get; init; } = [];

    /// <summary>Gets the files in the project that are not C# code.</summary>
    public IReadOnlyCollection<AdditionalFile> AdditionalFiles { get; init; } = [];

    /// <summary>Gets the values of the MSBuild properties, by property name.</summary>
    public IDictionary<string, string> BuildProperties { get; } = new Dictionary<string, string>();

    /// <summary>Gets the C# version, preprocessor symbols and compiler features of the project.</summary>
    public CSharpParseOptions ParseOptions { get; init; } = CSharpParseOptions.Default;

    /// <summary>Gets a value indicating whether the output of a source generator has to be cacheable.</summary>
    public bool RequireCacheableOutput { get; init; } = true;

    internal ImmutableArray<AdditionalText> AdditionalTexts => AdditionalFiles
        .Select(static file => new InMemoryText(file))
        .ToImmutableArray<AdditionalText>();
}