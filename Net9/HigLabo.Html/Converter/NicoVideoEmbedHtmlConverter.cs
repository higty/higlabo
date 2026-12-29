using System.Text.RegularExpressions;

namespace HigLabo.Html;

public static class NicoVideoEmbedHtmlConverter
{
    public static EmbedHtmlResult? CreateEmbedHtml(Uri uri)
    {
        if (EmbedHtmlResult.IsValidUrl(uri) == false || uri.Host is not ("nicovideo.jp" or "www.nicovideo.jp" or "sp.nicovideo.jp" or "nico.ms")) { return null; }
        var video = Regex.Match(uri.AbsolutePath.TrimEnd('/'), uri.Host == "nico.ms" ? @"^/((?:sm|nm|so)?[0-9]+)$" : @"^/watch/((?:sm|nm|so)?[0-9]+)$");
        if (video.Success == false) { return null; }

        var player = $"https://embed.nicovideo.jp/watch/{video.Groups[1].Value}";
        return EmbedHtmlResult.CreateIframe("ニコニコ動画", uri.GetLeftPart(UriPartial.Path), player, 0);
    }
}
