using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BaseFx.CodeAnalysis.Testing;

internal sealed class BuildProperties(IDictionary<string, string> properties) : AnalyzerConfigOptionsProvider
{
    public override AnalyzerConfigOptions GlobalOptions { get; } = new Options(properties);
    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;
    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

    private sealed class Options(IDictionary<string, string> properties) : AnalyzerConfigOptions
    {
        private readonly Dictionary<string, string> _values = properties
            .ToDictionary(static property => $"build_property.{property.Key}",
                static property => property.Value, KeyComparer);

        public override IEnumerable<string> Keys => _values.Keys;
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) => _values.TryGetValue(key, out value);
    }
}