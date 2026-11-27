using HigLabo.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Text;

namespace HigLabo.Web;

public class WebAccessLogPropertySetter
{
    public Int64 MaxUploadFileSize { get; set; } = 209715200;
    public HashSet<string> RequestHeaderNames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Func<string, string>> HeaderValueFormatters { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> RequestBodyExcludedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> RequestBodyExcludedPathPrefixes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> SensitivePathParameterNames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> SensitiveQueryStringNames { get; } = new(StringComparer.OrdinalIgnoreCase) { "code", "state", "nonce" };
    public HashSet<string> SensitiveNames { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "ProxyAuthorization", "Cookie", "SetCookie", "RequestVerificationToken", "XCSRFToken", "XSRFToken",
        "Password", "PasswordHash", "Salt", "CurrentPassword", "NewPassword", "ConfirmPassword",
        "Token", "AccessToken", "RefreshToken", "IdToken", "TransferToken", "CodeVerifier",
        "ClientSecret", "Secret", "ApiKey", "XApiKey", "Credentials",
        "Card", "CardNumber", "Cvc", "Cvv", "SecurityCode", "BankAccount", "AccountNumber", "Iban", "PaymentDetails",
    };

    public async Task SetPropertyAsync(WebAccessLogTable.Record record, HttpContext httpContext, DateTimeOffset beginRequestTime, string userId, Guid? errorLogId)
    {
        var req = httpContext.Request;
        var endRequestTime = DateTimeOffset.Now;

        record.LogId = SequentialGuid.NewGuid();
        var f = httpContext.Features.Get<IHttpRequestFeature>();
        record.RequestUrl = FormatUrl(f?.RawTarget ?? req.GetDisplayUrl());
        record.HttpMethodName = req.Method;
        record.BeginRequestTime = beginRequestTime;
        record.EndRequestTime = endRequestTime;
        record.RequestDurationMilliSeconds = (endRequestTime - beginRequestTime).TotalMilliseconds;
        record.MachineName = Environment.MachineName;
        using var process = Process.GetCurrentProcess();
        record.ProcessName = process.ProcessName;
        record.ProcessId = process.Id;
        record.ThreadName = Thread.CurrentThread.Name ?? "";
        record.ThreadId = Thread.CurrentThread.ManagedThreadId;
        record.UserId = userId;
        record.UserHostAddress = req.GetClientIPAddressText();
        record.UserHostName = "";
        record.UserAgent = "";
        record.Referer = "";
        var headers = new StringBuilder();
        foreach (var header in req.Headers)
        {
            var value = "";
            if (this.HeaderValueFormatters.TryGetValue(header.Key, out var formatter))
            {
                value = formatter(header.Value.ToString());
            }
            else if (this.RequestHeaderNames.Contains(header.Key))
            {
                value = header.Value.ToString();
            }
            if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase))
            {
                record.UserHostName = value;
            }
            else if (header.Key.Equals("User-Agent", StringComparison.OrdinalIgnoreCase))
            {
                record.UserAgent = value;
            }
            else if (header.Key.Equals("Referer", StringComparison.OrdinalIgnoreCase))
            {
                record.Referer = value;
            }
            headers.Append(header.Key).Append(": ").AppendLine(value);
        }
        record.RequestHeaderData = headers.ToString();

        record.RequestBodyData = "";
        var isBodyExcluded = this.RequestBodyExcludedPaths.Contains(req.Path.Value?.TrimEnd('/') ?? "")
            || this.RequestBodyExcludedPathPrefixes.Any(x => req.Path.StartsWithSegments(x, StringComparison.OrdinalIgnoreCase));
        if (!isBodyExcluded)
        {
            if (req.ContentLength > MaxUploadFileSize)
            {
                record.RequestBodyData = "Content body size is too large.";
            }
            else if (req.HasJsonContentType())
            {
                var body = await req.GetRequestBodyTextAsync();
                try
                {
                    var token = JToken.Parse(body);
                    if (token is JContainer container)
                    {
                        foreach (var property in container.Descendants().OfType<JProperty>().Where(x => IsSensitiveName(x.Name)))
                        {
                            property.Value = "[REDACTED]";
                        }
                        record.RequestBodyData = token.ToString(Formatting.None);
                    }
                }
                catch (JsonException)
                {
                    // A malformed body can still contain credentials; leave it out of the log.
                }
            }
            else if (req.ContentType?.StartsWith("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) == true)
            {
                var fields = QueryHelpers.ParseQuery(await req.GetRequestBodyTextAsync());
                record.RequestBodyData = QueryHelpers.AddQueryString("", fields.Where(x => !IsSensitiveName(x.Key))).TrimStart('?');
            }
        }
        record.ResponseStatusCode = httpContext.Response.StatusCode;
        record.RequestLength = record.RequestHeaderData.Length + record.RequestBodyData.Length;
        record.ResponseLength = (Int32)(httpContext.Response.ContentLength ?? -1);
        record.ErrorLogId = errorLogId;
    }
    private bool IsSensitiveName(string name)
    {
        return this.SensitiveNames.Contains(name) || this.SensitiveNames.Contains(name.Replace("_", "").Replace("-", ""));
    }
    public string FormatUrl(string url)
    {
        var fragmentIndex = url.IndexOf('#');
        if (fragmentIndex >= 0) { url = url[..fragmentIndex]; }
        var queryIndex = url.IndexOf('?');
        var path = url;
        if (queryIndex >= 0)
        {
            path = url[..queryIndex];
        }
        var parts = path.Split('/');
        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (this.SensitivePathParameterNames.Contains(Uri.UnescapeDataString(parts[i])))
            {
                parts[i + 1] = "[REDACTED]";
            }
        }
        var logPath = string.Join('/', parts);
        if (queryIndex < 0) { return logPath; }
        var query = QueryHelpers.ParseQuery(url[queryIndex..]);
        return QueryHelpers.AddQueryString(logPath, query.Where(x => !IsSensitiveName(x.Key)
            && !this.SensitiveQueryStringNames.Contains(x.Key)));
    }
}
