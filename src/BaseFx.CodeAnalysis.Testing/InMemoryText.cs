using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace BaseFx.CodeAnalysis.Testing;

internal sealed class InMemoryText(AdditionalFile file) : AdditionalText
{
    public override string Path => file.Path;
    public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(file.Content, Encoding.UTF8);
}