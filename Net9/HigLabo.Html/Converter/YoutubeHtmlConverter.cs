using HigLabo.Core;
using HigLabo.Html.Converter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

namespace HigLabo.Html;

public class YoutubeEmbedHtmlConverter : RegexHtmlConverter, IUrlConverter
{
    public static class RegexList
    {
        public static Regex P_https_www_youtube_com = new Regex("<p>(?<Url>https://www.youtube.com/[^<]*)</p>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        public static Regex P_https_youtu_be = new Regex("<p>(?<Url>https://youtu.be/[^<]*)</p>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    }

    public List<string> UrlList { get; init; } = new List<string>();

    protected override IEnumerable<Regex> GetRegexList()
    {
        yield return RegexList.P_https_www_youtube_com;
        yield return RegexList.P_https_youtu_be;
    }
    protected override ValueTask<String> ReplaceAsync(Match match)
    {
        var m = match;
        var url = m.Groups["Url"].Value;
        this.UrlList.Add(url);

        var videoID = GetVideoID(url);
        var html = CreateEmbedHtml(videoID);
        return ValueTask.FromResult(html);
    }
    public static String GetVideoID(String url)
    {
        var id = "";
        id = GetVideoIDFromUrl(url);
        if (id.IsNullOrEmpty() == false) { return id; }
        id = GetYoutubeIDFromShortUrl(url);
        if (id.IsNullOrEmpty() == false) { return id; }
        return "";
    }
    private static String GetVideoIDFromUrl(String url)
    {
        if (url.StartsWith("https://www.youtube.com/watch?v="))
        {
            return url.ExtractString('=', null);
        }
        return "";
    }
    private static String GetYoutubeIDFromShortUrl(String url)
    {
        if (url.StartsWith("https://youtu.be/"))
        {
            return url.Substring(17, url.Length - 17);
        }
        return "";
    }
    public static String CreateEmbedHtml(String videoID)
    {
        return String.Format("<iframe src=\"//www.youtube.com/embed/{0}?rel=0\"", videoID)
             + " frameborder=\"0\" webkitallowfullscreen mozallowfullscreen allowfullscreen></iframe>";
    }
    public static EmbedHtmlResult? CreateEmbedHtml(Uri uri, int startSeconds)
    {
        if (EmbedHtmlResult.IsValidUrl(uri) == false || uri.Host is not ("youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtu.be")) { return null; }
        var path = uri.AbsolutePath.TrimEnd('/');
        var query = HttpUtility.ParseQueryString(uri.Query);
        var videoId = uri.Host == "youtu.be" ? path.TrimStart('/')
            : path == "/watch" ? query["v"] ?? ""
            : Regex.Match(path, @"^/(?:shorts|live|embed)/([\w-]+)$").Groups[1].Value;
        if (Regex.IsMatch(videoId, @"\A[A-Za-z0-9_-]{11}\z") == false) { return null; }

        if (startSeconds == 0)
        {
            var time = query["t"] ?? query["start"] ?? "";
            var match = Regex.Match(time, @"\A(?:([0-9]{1,4})h)?(?:([0-9]{1,5})m)?(?:([0-9]{1,7})s?)?\z");
            if (match.Success)
            {
                int.TryParse(match.Groups[1].Value, out var hours);
                int.TryParse(match.Groups[2].Value, out var minutes);
                int.TryParse(match.Groups[3].Value, out var seconds);
                startSeconds = hours * 3600 + minutes * 60 + seconds;
            }
        }
        var source = $"https://www.youtube.com/watch?v={videoId}";
        var player = $"https://www.youtube.com/embed/{videoId}";
        if (startSeconds > 0)
        {
            source += $"&t={startSeconds}s";
            player += $"?start={startSeconds}";
        }
        return EmbedHtmlResult.CreateIframe("YouTube", source, player, path.StartsWith("/shorts/") ? 640 : 0);
    }
}
