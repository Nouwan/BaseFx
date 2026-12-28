using Microsoft.CodeAnalysis;

namespace BaseFx.CodeAnalysis.Testing;

internal sealed record ExpectedDiagnostic(string Id, FileLinePositionSpan Location)
{
    public bool Matches(Diagnostic diagnostic) => (diagnostic.Id == Id) && diagnostic.Location.GetLineSpan().Equals(Location);
}