using System.Net;

namespace HigLabo.Html;

public sealed class EmbedHtmlResult
{
    public string Service { get; }
    public string Source { get; }
    public string Html { get; }
    public int Height { get; }

    internal EmbedHtmlResult(string service, string source, string html, int height)
    {
        Service = service;
        Source = source;
        Html = html;
        Height = height;
    }

    internal static bool IsValidUrl(Uri uri)
    {
        return uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0;
    }

    internal static EmbedHtmlResult CreateIframe(string service, string source, string playerUrl, int height)
    {
        var size = height == 0 ? "class=\"width-100-percent height-100-percent\"" : $"class=\"width-100-percent\" height=\"{height}\"";
        var html = $"""
            <iframe {size} title="{service}" src="{WebUtility.HtmlEncode(playerUrl)}" loading="lazy" frameborder="0" allow="fullscreen; picture-in-picture; encrypted-media" allowfullscreen referrerpolicy="strict-origin-when-cross-origin"></iframe>
            """;
        return new EmbedHtmlResult(service, source, html, height);
    }
}
