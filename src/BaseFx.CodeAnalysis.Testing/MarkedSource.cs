using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace BaseFx.CodeAnalysis.Testing;

internal sealed partial class MarkedSource
{
    public const string Path = "Source.cs";

    private readonly List<ExpectedDiagnostic> _expectedDiagnostics;

    public MarkedSource(string markedCode)
    {
        Code = Marker.Replace(markedCode, "${code}");
        TextLineCollection lines = SourceText.From(Code).Lines;

        ExpectNoInvalidMarker(lines);
        _expectedDiagnostics = FindExpectedDiagnostics(markedCode, lines);
    }

    [GeneratedRegex(@"\{\|(?<ids>\w+(,\w+)*):(?<code>.*?)\|\}", RegexOptions.Singleline)]
    private static partial Regex Marker { get; }

    [GeneratedRegex(@"\{\||\|\}")]
    private static partial Regex InvalidMarker { get; }

    public string Code { get; }

    public static bool Contains(Diagnostic diagnostic) => diagnostic.Location.GetLineSpan().Path == Path;

    public void ExpectDiagnostics(IEnumerable<Diagnostic> diagnostics)
    {
        var missing = new List<ExpectedDiagnostic>();
        var unexpected = diagnostics.OrderBy(static diagnostic => diagnostic.Location.SourceSpan).ToList();

        foreach (ExpectedDiagnostic expected in _expectedDiagnostics)
        {
            if (unexpected.Find(expected.Matches) is { } reported)
            {
                unexpected.Remove(reported);
            }
            else
            {
                missing.Add(expected);
            }
        }

        Expect.NoDifferences(
            missing.Select(static diagnostic => $"{Position(diagnostic.Location)}: {diagnostic.Id}"),
            unexpected.Select(static diagnostic => $"{Position(diagnostic.Location.GetLineSpan())}: {diagnostic.Id}: {diagnostic.GetMessage(CultureInfo.InvariantCulture)}"),
            "The reported diagnostics are not the expected ones");
    }

    private void ExpectNoInvalidMarker(TextLineCollection lines)
    {
        Match invalidMarker = InvalidMarker.Match(Code);

        if (invalidMarker.Success)
        {
            int line = lines.GetLinePosition(invalidMarker.Index).Line + 1;
            throw new RoslynAssertException($"The marker at line {line} is nested or not written as {{|ID:code|}} or {{|ID1,ID2:code|}}.");
        }
    }

    private static string Position(FileLinePositionSpan location)
    {
        LinePosition start = location.StartLinePosition;
        LinePosition end = location.EndLinePosition;

        return $"{location.Path}({start.Line + 1},{start.Character + 1},{end.Line + 1},{end.Character + 1})";
    }

    private static List<ExpectedDiagnostic> FindExpectedDiagnostics(string markedCode, TextLineCollection lines)
    {
        var expectedDiagnostics = new List<ExpectedDiagnostic>();
        int removedLength = 0;

        foreach (Match marker in Marker.Matches(markedCode))
        {
            int codeLength = marker.Groups["code"].Length;
            var span = new TextSpan(marker.Index - removedLength, codeLength);
            var location = new FileLinePositionSpan(Path, lines.GetLinePositionSpan(span));

            expectedDiagnostics.AddRange(marker.Groups["ids"].Value.Split(',').Select(id => new ExpectedDiagnostic(id, location)));
            removedLength += marker.Length - codeLength;
        }

        return expectedDiagnostics;
    }
}