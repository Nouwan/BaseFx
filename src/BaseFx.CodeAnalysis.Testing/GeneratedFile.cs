namespace BaseFx.CodeAnalysis.Testing;

/// <summary>Represents a file that a source generator creates.</summary>
/// <param name="Name">The name of the file, such as <c>Order.g.cs</c>.</param>
/// <param name="Content">The C# code in the file.</param>
public sealed record GeneratedFile(string Name, string Content)
{
    internal void ExpectContent(string generatedContent)
    {
        string[] expectedLines = Content.ReplaceLineEndings("\n").Split('\n');
        string[] generatedLines = generatedContent.ReplaceLineEndings("\n").Split('\n');

        if (expectedLines.SequenceEqual(generatedLines))
        {
            return;
        }

        int equalLines = expectedLines.Zip(generatedLines).TakeWhile(static lines => lines.First == lines.Second).Count();

        throw new RoslynAssertException($"""
            Generated file '{Name}' differs at line {equalLines + 1}
              expected: {expectedLines.ElementAtOrDefault(equalLines) ?? "<end of file>"}
              actual:   {generatedLines.ElementAtOrDefault(equalLines) ?? "<end of file>"}

            Full generated file:
            {generatedContent}
            """.ReplaceLineEndings("\n"));
    }
}