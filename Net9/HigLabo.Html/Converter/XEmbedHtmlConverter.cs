using System.Text.RegularExpressions;

namespace HigLabo.Html;

public static class XEmbedHtmlConverter
{
    public static EmbedHtmlResult? CreateEmbedHtml(Uri uri)
    {
        if (EmbedHtmlResult.IsValidUrl(uri) == false || uri.Host is not ("x.com" or "www.x.com" or "twitter.com" or "www.twitter.com" or "mobile.twitter.com")) { return null; }
        var post = Regex.Match(uri.AbsolutePath.TrimEnd('/'), @"^/(?:[A-Za-z0-9_]{1,15}|i/web)/status/([0-9]{1,20})(?:/(?:photo|video)/[0-9]+)?$");
        if (post.Success == false) { return null; }

        var player = $"https://platform.twitter.com/embed/Tweet.html?id={post.Groups[1].Value}&dnt=true";
        return EmbedHtmlResult.CreateIframe("X", uri.GetLeftPart(UriPartial.Path), player, 600);
    }
}
