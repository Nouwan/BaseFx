namespace BaseFx.CodeAnalysis.Testing;

/// <summary>Thrown when an assertion fails.</summary>
public sealed class RoslynAssertException(string message) : Exception(message);