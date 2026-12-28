namespace BaseFx.CodeAnalysis.Testing;

/// <summary>Represents a file in the project that is not C# code.</summary>
/// <param name="Path">The path of the file, such as <c>orders.json</c>.</param>
/// <param name="Content">The text in the file.</param>
public sealed record AdditionalFile(string Path, string Content);