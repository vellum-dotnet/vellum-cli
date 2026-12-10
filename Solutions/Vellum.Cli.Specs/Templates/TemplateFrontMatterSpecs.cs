// <copyright file="TemplateFrontMatterSpecs.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

namespace Vellum.Cli.Specs.Templates;

using NUnit.Framework;

using Vellum.Cli.Templates;

/// <summary>
/// Guards the Markdig YAML front-matter parsing used when a template package is installed.
/// </summary>
[TestFixture]
public class TemplateFrontMatterSpecs
{
    // Content of Solutions/Vellum.Templates.Blog/post/template.md.
    private const string BlogPostTemplate = """
        ---
        ContentType: "application/vnd.endjin.ssg.blogs+md"
        Title: ""
        Slug: ""
        Date: "9999-12-31T23:59:59.9999999+00:00"
        PublicationStatus: Draft
        Author: ""
        Category:
        - ""
        Tags:
        - ""
        FAQs:
            - Q: ""
              A: ""
        HeaderImageUrl: ""
        Excerpt: ""
        ---
        """;

    [Test]
    public void ReadsContentTypeFromTheBlogPostTemplate()
    {
        Assert.That(TemplateFrontMatter.ReadContentType(BlogPostTemplate), Is.EqualTo("application/vnd.endjin.ssg.blogs+md"));
    }

    [Test]
    public void ReadsContentTypeWithWindowsLineEndings()
    {
        string markdown = BlogPostTemplate.ReplaceLineEndings("\r\n");

        Assert.That(TemplateFrontMatter.ReadContentType(markdown), Is.EqualTo("application/vnd.endjin.ssg.blogs+md"));
    }

    [Test]
    public void ReturnsNullWhenFrontMatterHasNoContentType()
    {
        const string markdown = """
            ---
            Title: "A post"
            Author: "Someone"
            ---

            # Heading
            """;

        Assert.That(TemplateFrontMatter.ReadContentType(markdown), Is.Null);
    }

    [Test]
    public void ReturnsNullWhenContentTypeHasNoValue()
    {
        const string markdown = """
            ---
            ContentType:
            Title: "A post"
            ---

            # Heading
            """;

        Assert.That(TemplateFrontMatter.ReadContentType(markdown), Is.Null);
    }

    [Test]
    public void ReturnsNullWhenFrontMatterBlockIsEmpty()
    {
        const string markdown = """
            ---
            ---
            # Heading
            """;

        Assert.That(TemplateFrontMatter.ReadContentType(markdown), Is.Null);
    }

    [Test]
    public void ReturnsNullForEmptyMarkdown()
    {
        Assert.That(TemplateFrontMatter.ReadContentType(string.Empty), Is.Null);
    }

    [Test]
    public void ReturnsNullWhenThereIsNoFrontMatter()
    {
        const string markdown = """
            # Heading

            ContentType: "application/vnd.endjin.ssg.blogs+md"
            """;

        Assert.That(TemplateFrontMatter.ReadContentType(markdown), Is.Null);
    }
}
