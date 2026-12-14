using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace Plugboard.CodeAnalysis.Tests;

internal sealed class TemplateToolsTests
{
    private static readonly Assembly Templates = typeof(TemplateToolsTests).Assembly;

    [Test]
    public void RenderTemplate_WithEmbeddedTemplate_ShouldRenderModel()
    {
        // Arrange
        var model = new { Name = "Plugboard" };

        // Act
        SourceText source = TemplateTools.RenderTemplate(Templates, "Greeting", model);

        // Assert
        Assert.That(source.ToString(), Is.EqualTo("Hello Plugboard!"));
        Assert.That(source.Encoding, Is.EqualTo(Encoding.UTF8));
    }

    [Test]
    public void RenderTemplate_WithMissingTemplate_ShouldThrow()
    {
        // Act
        static void Render() => TemplateTools.RenderTemplate(Templates, "Missing", new { });

        // Assert
        Assert.That(Render, Throws.InvalidOperationException.With.Message.Contains("Missing.sbn-cs"));
    }

    [Test]
    public void RenderTemplate_WithTemplateThatDoesNotParse_ShouldThrow()
    {
        // Act
        static void Render() => TemplateTools.RenderTemplate(Templates, "Broken", new { });

        // Assert
        Assert.That(Render, Throws.InvalidOperationException.With.Message.Contains("'Broken' has parse errors"));
    }

    [Test]
    public void RenderTemplate_WithTemplateInOtherAssembly_ShouldThrow()
    {
        // Arrange
        Assembly other = typeof(TemplateTools).Assembly;

        // Act
        void Render() => TemplateTools.RenderTemplate(other, "Greeting", new { });

        // Assert
        Assert.That(Render, Throws.InvalidOperationException.With.Message.Contains("Greeting.sbn-cs"));
    }
}