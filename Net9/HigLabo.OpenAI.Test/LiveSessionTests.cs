using System.Net;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace HigLabo.OpenAI.Test;

[TestClass]
public class LiveSessionTests
{
    [TestMethod]
    public async Task CreatesWebRtcSessionWithDelegationAndReadsSdpAnswer()
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var client = new OpenAIClient("test-key", http);
        var parameter = new LiveSessionCreateParameter
        {
            Session = new()
            {
                Model = ModelNames.Gpt_Live_1_1,
                Instructions = "Speak Japanese and ask the backend for current facts.",
                Audio = new() { Output = new() { Voice = new { id = "voice_custom" } } },
                Delegation = new()
                {
                    Type = "responses",
                    Acknowledgement_Delay_Ms = 400,
                    Responses = new()
                    {
                        Model = ModelNames.Gpt_6_Luna,
                        Tools = new() { new WebSearchTool() },
                        Tool_Choice = "auto",
                        Reasoning = new() { Effort = "low" },
                    },
                },
                Wake_Policy = new() { Vad_Threshold = 0.6 },
                Store = false,
            },
            Transport = new() { Sdp = "v=0\r\ns=Offer\r\n" },
        };

        var response = await client.LiveSessionCreateAsync(parameter);

        Assert.AreEqual("POST", handler.Method);
        Assert.AreEqual("https://api.openai.com/v1/live/sessions", handler.Url);
        Assert.AreEqual("Bearer test-key", handler.Authorization);
        Assert.AreEqual("application/json", handler.ContentType);
        Assert.AreEqual("gpt-live-1.1", (string?)handler.Body?["session"]?["model"]);
        Assert.AreEqual("voice_custom", (string?)handler.Body?["session"]?["audio"]?["output"]?["voice"]?["id"]);
        Assert.AreEqual("responses", (string?)handler.Body?["session"]?["delegation"]?["type"]);
        Assert.AreEqual("gpt-6-luna", (string?)handler.Body?["session"]?["delegation"]?["responses"]?["model"]);
        Assert.AreEqual("web_search", (string?)handler.Body?["session"]?["delegation"]?["responses"]?["tools"]?[0]?["type"]);
        Assert.AreEqual("low", (string?)handler.Body?["session"]?["delegation"]?["responses"]?["reasoning"]?["effort"]);
        Assert.AreEqual(400, (int?)handler.Body?["session"]?["delegation"]?["acknowledgement_delay_ms"]);
        Assert.AreEqual("speech", (string?)handler.Body?["session"]?["wake_policy"]?["type"]);
        Assert.AreEqual(0.6, (double?)handler.Body?["session"]?["wake_policy"]?["vad_threshold"]);
        Assert.AreEqual(false, (bool?)handler.Body?["session"]?["store"]);
        Assert.AreEqual("webrtc", (string?)handler.Body?["transport"]?["type"]);
        Assert.AreEqual(parameter.Transport.Sdp, (string?)handler.Body?["transport"]?["sdp"]);
        Assert.AreEqual("live_opaque_id", response.Session.Id);
        Assert.AreEqual("webrtc", response.Transport.Type);
        Assert.AreEqual("v=0\r\ns=Answer\r\n", response.Transport.Sdp);
        Assert.AreEqual(HttpStatusCode.Created, ((IRestApiResponse)response).StatusCode);
        Assert.AreSame(parameter, ((IRestApiResponse)response).Parameter);
    }

    [TestMethod]
    [DataRow(ModelNames.Gpt_Live_1)]
    [DataRow(ModelNames.Gpt_Live_1_1)]
    public async Task MinimalRequestOmitsOptionalSessionSettings(string model)
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var client = new OpenAIClient("test-key", http);
        var parameter = new LiveSessionCreateParameter
        {
            Session = new() { Model = model },
            Transport = new() { Sdp = "offer" },
        };

        await client.LiveSessionCreateAsync(parameter, CancellationToken.None);

        Assert.IsTrue(JToken.DeepEquals(JObject.Parse("""{"session":{"model":"MODEL"},"transport":{"type":"webrtc","sdp":"offer"}}""".Replace("MODEL", model)), handler.Body));
    }

    [TestMethod]
    public async Task LiveErrorsUseTheExistingServerException()
    {
        using var handler = new RecordingHandler
        {
            StatusCode = HttpStatusCode.Forbidden,
            ResponseBody = """{"error":{"code":"model_not_found","message":"Live access is required.","type":"permission_error"}}""",
        };
        using var http = new HttpClient(handler);
        var client = new OpenAIClient("test-key", http);

        var error = await Assert.ThrowsExceptionAsync<OpenAIServerException>(async () =>
            await client.LiveSessionCreateAsync(new LiveSessionCreateParameter()));

        Assert.AreEqual("model_not_found", error.Error.Code);
        Assert.AreEqual(HttpStatusCode.Forbidden, error.Response.StatusCode);
        Assert.AreEqual(1, handler.RequestCount);
    }

    [TestMethod]
    public async Task LiveSessionCreationPropagatesCancellation()
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var client = new OpenAIClient("test-key", http);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsExceptionAsync<TaskCanceledException>(async () =>
            await client.LiveSessionCreateAsync(new LiveSessionCreateParameter(), cancellation.Token));

        Assert.AreEqual(0, handler.RequestCount);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Method { get; private set; }
        public string? Url { get; private set; }
        public string? Authorization { get; private set; }
        public string? ContentType { get; private set; }
        public JObject? Body { get; private set; }
        public int RequestCount { get; private set; }
        public HttpStatusCode StatusCode { get; init; } = HttpStatusCode.Created;
        public string ResponseBody { get; init; } = """
            {"session":{"id":"live_opaque_id"},"transport":{"type":"webrtc","sdp":"v=0\r\ns=Answer\r\n"}}
            """;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestCount++;
            Method = request.Method.Method;
            Url = request.RequestUri!.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            ContentType = request.Content?.Headers.ContentType?.MediaType;
            Body = JObject.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(StatusCode)
            {
                Content = new StringContent(ResponseBody, Encoding.UTF8, "application/json"),
            };
        }
    }
}
