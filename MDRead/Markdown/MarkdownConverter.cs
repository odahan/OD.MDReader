using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MDRead.Constants;
using System.Net;

namespace MDRead.Markdown;

/// <summary>
/// Converts Markdown documents into safe HTML by using a configured Markdig pipeline.
/// </summary>
internal static class MarkdownConverter
{
    private static readonly MarkdownPipeline Pipeline = CreatePipeline();

    /// <summary>
    /// Converts Markdown source into an HTML fragment.
    /// </summary>
    /// <param name="markdown">The Markdown source.</param>
    /// <returns>The generated HTML fragment.</returns>
    public static string ToHtml(string markdown)
    {
        return Markdig.Markdown.ToHtml(Parse(markdown), Pipeline);
    }

    /// <summary>
    /// Renders the preview with offsets into the original Markdown source.
    /// </summary>
    public static string ToPreviewHtml(string markdown) =>
        MarkdownTextSynchronizer.RenderPreview(Parse(markdown), Pipeline, markdown);

    private static MarkdownDocument Parse(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var document = Markdig.Markdown.Parse(markdown, Pipeline);
        SanitizeLinks(document);
        return document;
    }

    /// <summary>
    /// Removes executable and unsupported URI schemes from links and images.
    /// </summary>
    /// <param name="document">The parsed Markdown document.</param>
    private static void SanitizeLinks(MarkdownDocument document)
    {
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (!IsSafeTarget(link.Url))
            {
                link.Url = string.Empty;
                link.GetDynamicUrl = null;
            }
        }

        foreach (var autolink in document.Descendants<AutolinkInline>())
        {
            if (!IsSafeTarget(autolink.Url))
            {
                autolink.Url = string.Empty;
            }
        }
    }

    /// <summary>
    /// Determines whether a Markdown target can safely be rendered as an HTML URL.
    /// </summary>
    /// <param name="target">The target to validate.</param>
    /// <returns><see langword="true"/> for relative targets and approved URI schemes.</returns>
    private static bool IsSafeTarget(string? target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return true;
        }

        // Attributes decode character references before the browser resolves the URL.
        var decodedTarget = WebUtility.HtmlDecode(target);
        if (decodedTarget.Any(char.IsControl))
        {
            return false;
        }

        // Scheme-relative and UNC targets can reach a remote host from an exported file.
        if (decodedTarget.StartsWith("//", StringComparison.Ordinal)
            || decodedTarget.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return false;
        }

        var colonIndex = decodedTarget.IndexOf(':');
        var separatorIndex = decodedTarget.IndexOfAny(['/', '\\', '?', '#']);
        if (colonIndex <= 0 || (separatorIndex >= 0 && colonIndex > separatorIndex))
        {
            // No explicit scheme: a fragment or relative path.
            return true;
        }

        if (!Uri.TryCreate(decodedTarget, UriKind.Absolute, out var uri)
            || SecurityConstants.IsRemoteFileUri(uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp
            || uri.Scheme == Uri.UriSchemeHttps
            || uri.Scheme == Uri.UriSchemeMailto
            || uri.IsFile;
    }

    /// <summary>
    /// Creates the immutable Markdown pipeline shared by all preview and export operations.
    /// </summary>
    /// <returns>The configured safe Markdown pipeline.</returns>
    private static MarkdownPipeline CreatePipeline()
    {
        var builder = new MarkdownPipelineBuilder()
            .UsePreciseSourceLocation()
            .UsePipeTables()
            .UseGridTables()
            .UseTaskLists()
            .UseAutoLinks()
            .UseAutoIdentifiers()
            .UseDefinitionLists()
            .UseFootnotes()
            .UseEmphasisExtras()
            .UseListExtras()
            .DisableHtml();

        builder.Extensions.Add(new SafeUnderlineExtension());
        return builder.Build();
    }
}
