// <copyright file="TemplateFrontMatter.cs" company="Endjin Limited">
// Copyright (c) Endjin Limited. All rights reserved.
// </copyright>

using System.Collections.Generic;
using System.Linq;
using Markdig;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using YamlDotNet.Serialization;

namespace Vellum.Cli.Templates;

/// <summary>
/// Reads values from the YAML front matter of a template's markdown file.
/// </summary>
public static class TemplateFrontMatter
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseYamlFrontMatter()
        .Build();

    /// <summary>
    /// Returns the <c>ContentType</c> value from the markdown's YAML front matter.
    /// </summary>
    /// <param name="markdown">The markdown text, including any front matter.</param>
    /// <returns>The content type, or <c>null</c> if there is no front matter or it has no <c>ContentType</c> key.</returns>
    public static string? ReadContentType(string markdown)
    {
        MarkdownDocument doc = Markdown.Parse(markdown, Pipeline);
        YamlFrontMatterBlock? yamlBlock = doc.Descendants<YamlFrontMatterBlock>().FirstOrDefault();

        if (yamlBlock == null)
        {
            return null;
        }

        IDeserializer deserializer = new DeserializerBuilder().IgnoreUnmatchedProperties().IgnoreFields().Build();
        string yaml = string.Join(System.Environment.NewLine, yamlBlock.Lines.Lines.Select(stringLine => stringLine.ToString()).Where(value => !string.IsNullOrEmpty(value)));
        Dictionary<string, dynamic>? frontMatter = deserializer.Deserialize<Dictionary<string, dynamic>>(yaml);

        if (frontMatter != null && frontMatter.TryGetValue("ContentType", out dynamic? contentType))
        {
            return contentType;
        }

        return null;
    }
}
