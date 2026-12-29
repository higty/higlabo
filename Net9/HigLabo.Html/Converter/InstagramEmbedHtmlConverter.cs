using System.Text.RegularExpressions;

namespace HigLabo.Html;

public static class InstagramEmbedHtmlConverter
{
    public static EmbedHtmlResult? CreateEmbedHtml(Uri uri)
    {
        if (EmbedHtmlResult.IsValidUrl(uri) == false || uri.Host is not ("instagram.com" or "www.instagram.com")) { return null; }
        var item = Regex.Match(uri.AbsolutePath.TrimEnd('/'), @"^/(?:[A-Za-z0-9_.]+/)?(p|reel|tv)/([A-Za-z0-9_-]{1,64})$");
        if (item.Success == false) { return null; }

        var source = $"https://www.instagram.com/{item.Groups[1].Value}/{item.Groups[2].Value}/";
        return EmbedHtmlResult.CreateIframe("Instagram", source, source + "embed/captioned/", 720);
    }
}
