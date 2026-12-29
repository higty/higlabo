using System.Text.RegularExpressions;

namespace HigLabo.Html;

public static class TikTokEmbedHtmlConverter
{
    public static EmbedHtmlResult? CreateEmbedHtml(Uri uri)
    {
        if (EmbedHtmlResult.IsValidUrl(uri) == false || uri.Host is not ("tiktok.com" or "www.tiktok.com" or "m.tiktok.com")) { return null; }
        var clip = Regex.Match(uri.AbsolutePath.TrimEnd('/'), @"^/@[A-Za-z0-9_.]+/video/([0-9]{1,20})$");
        if (clip.Success == false) { return null; }

        var player = $"https://www.tiktok.com/player/v1/{clip.Groups[1].Value}";
        return EmbedHtmlResult.CreateIframe("TikTok", uri.GetLeftPart(UriPartial.Path), player, 640);
    }
}
