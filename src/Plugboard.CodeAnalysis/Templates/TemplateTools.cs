using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis.Text;
using Scriban;

namespace Plugboard.CodeAnalysis;

public static class TemplateTools
{
    private static readonly ConcurrentDictionary<(Assembly Assembly, string Name), Template> TemplateCache = new();

    /// <summary>
    /// Renders the Scriban template embedded in <paramref name="assembly"/> with the LogicalName
    /// <c>{templateName}.sbn-cs</c>.
    /// </summary>
    public static SourceText RenderTemplate(Assembly assembly, string templateName, object model)
    {
        Template template = TemplateCache.GetOrAdd((assembly, templateName), Load);
        return SourceText.From(template.Render(model), Encoding.UTF8);
    }

    private static Template Load((Assembly Assembly, string Name) key)
    {
        var template = Template.Parse(ReadEmbeddedTemplate(key.Assembly, key.Name));

        if (template.HasErrors)
        {
            throw new InvalidOperationException(
                $"Scriban template '{key.Name}' has parse errors: {string.Join("; ", template.Messages)}");
        }

        return template;
    }

    private static string ReadEmbeddedTemplate(Assembly assembly, string templateName)
    {
        var resourceName = $"{templateName}.sbn-cs";

        using Stream stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"No embedded resource '{resourceName}'. Ensure the template is included as an EmbeddedResource with that LogicalName.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
