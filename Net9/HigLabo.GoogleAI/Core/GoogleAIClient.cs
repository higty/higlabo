using HigLabo.Core;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;

namespace HigLabo.GoogleAI;

public class HttpRequestMessageEventArgs : EventArgs
{
    public HttpRequestMessage RequestMessage { get; init; }

    public HttpRequestMessageEventArgs(HttpRequestMessage requestMessage)
    {
        this.RequestMessage = requestMessage;
    }
}
public partial class GoogleAIClient
{
    public static HttpClient DefaultHttpClient { get; } = new HttpClient()
    {
        Timeout = TimeSpan.FromMinutes(10),
    };
    
    public event EventHandler<HttpRequestMessageEventArgs>? PreSendRequest;

    public string ApiUrl
    {
        get
        {
            return $"https://generativelanguage.googleapis.com/v1beta/";
        }
    }
    public HttpClient HttpClient { get; set; } = DefaultHttpClient;
    public IJsonConverter JsonConverter { get; set; } = new GoogleAIJsonConverter();
    public GoogleAISettings Settings { get; init; } = new();

    public GoogleAIClient(string apiKey)
    {
        this.Settings.ApiKey = apiKey;
    }
    public GoogleAIClient(GoogleAISettings settings)
    {
        this.Settings = settings;
    }
    public GoogleAIClient(GoogleAISettings settings, HttpClient httpClient)
    {
        this.Settings = settings;
        this.HttpClient = httpClient;
    }

    private HttpRequestMessage CreateRequestMessage<TParameter>(TParameter parameter)
             where TParameter : IRestApiParameter
    {
        var p = parameter;
        var httpMethod = p.HttpMethod.ToUpperInvariant() switch
        {
            "GET" => HttpMethod.Get,
            "POST" => HttpMethod.Post,
            "DELETE" => HttpMethod.Delete,
            _ => throw SwitchStatementNotImplementException.Create(p.HttpMethod),
        };
        var apiPath = p.GetApiPath();
        var interactionsVersion = p switch
        {
            InteractionsCreateParameter create => create.ApiVersion ?? this.Settings.InteractionsApiVersion,
            InteractionsGetParameter get => get.ApiVersion ?? this.Settings.InteractionsApiVersion,
            InteractionsDeleteParameter delete => delete.ApiVersion ?? this.Settings.InteractionsApiVersion,
            InteractionsCancelParameter cancel => cancel.ApiVersion ?? this.Settings.InteractionsApiVersion,
            _ => null,
        };
        var apiUrl = interactionsVersion switch
        {
            null or "v1beta" => this.ApiUrl,
            "v1" => "https://generativelanguage.googleapis.com/v1/",
            _ => throw new ArgumentException($"Unsupported Interactions API version: {interactionsVersion}"),
        };
        if (p is ModelsGenerateContentParameter { Stream: true })
        {
            apiPath += apiPath.Contains('?') ? "&alt=sse" : "?alt=sse";
        }
        var request = new HttpRequestMessage(httpMethod, apiUrl + apiPath);
        if (!string.IsNullOrWhiteSpace(this.Settings.ApiKey))
        {
            request.Headers.Add("x-goog-api-key", this.Settings.ApiKey.Trim());
        }
        return request;
    }
    private async Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request, HttpCompletionOption httpCompletionOption, CancellationToken cancellationToken)
    {
        this.PreSendRequest?.Invoke(this, new HttpRequestMessageEventArgs(request));
        var res = await this.HttpClient.SendAsync(request, httpCompletionOption, cancellationToken);
        return res;
    }
    private async Task<TResponse> CreateResponse<TResponse>(object parameter, HttpRequestMessage request, string requestBodyText, HttpResponseMessage response)
             where TResponse : RestApiResponse, new()
    {
        var res = response;
        var bodyText = await res.Content.ReadAsStringAsync();
        if (res.IsSuccessStatusCode)
        {
            var o = bodyText.IsNullOrWhiteSpace() ? new TResponse() : this.JsonConverter.DeserializeObject<TResponse>(bodyText);
            o.SetProperty(parameter, requestBodyText, request, res, bodyText);
            return o;
        }
        else
        {
            var errorResponse = this.JsonConverter.DeserializeObject<GoogleAIServerErrorResponse>(bodyText);
            throw new GoogleAIServerException(parameter, request, requestBodyText, response, bodyText, errorResponse);
        }
    }

    public async ValueTask<TResponse> SendJsonAsync<TParameter, TResponse>(TParameter parameter)
        where TParameter : RestApiParameter, IRestApiParameter
        where TResponse : RestApiResponse, new()
    {
        return await this.SendJsonAsync<TParameter, TResponse>(parameter, CancellationToken.None);
    }
    public async ValueTask<TResponse> SendJsonAsync<TParameter, TResponse>(TParameter parameter, CancellationToken cancellationToken)
        where TParameter : RestApiParameter, IRestApiParameter
        where TResponse : RestApiResponse, new()
    {
        var req = this.CreateRequestMessage(parameter);
        var requestBodyText = "";
        if (req.Method == HttpMethod.Post)
        {
            requestBodyText = this.JsonConverter.SerializeObject(parameter.GetRequestBody());
            req.Content = new StringContent(requestBodyText, Encoding.UTF8, new MediaTypeHeaderValue("application/json"));
        }
        Debug.WriteLine(requestBodyText);
        var res = await this.SendRequestAsync(req, HttpCompletionOption.ResponseContentRead, cancellationToken);
        return await this.CreateResponse<TResponse>(parameter, req, requestBodyText, res);
    }
}

internal static class GoogleAIQueryString
{
    public static string Create(params (string Name, object? Value)[] values)
    {
        var pairs = new List<string>();
        foreach (var (name, value) in values)
        {
            var text = value is bool flag ? (flag ? "true" : "false") :
                Convert.ToString(value, CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(text)) { continue; }
            pairs.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(text)}");
        }
        return string.Join("&", pairs);
    }
}
