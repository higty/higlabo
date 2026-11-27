using System.Net;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace HigLabo.OpenAI.Test;

[TestClass]
public class AzureRequestTests
{
    [TestMethod]
    [DataRow("https://example.openai.azure.com")]
    [DataRow("https://example.openai.azure.com/")]
    [DataRow("https://example.openai.azure.com/openai/v1")]
    [DataRow("https://example.openai.azure.com/openai/v1/")]
    [DataRow("https://example.services.ai.azure.com/")]
    [DataRow("https://example.services.ai.azure.com/openai/v1/")]
    public async Task V1ResponsesUseDeploymentInBodyAndApiKeyHeader(string endpointUrl)
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var settings = new AzureSettings("azure-test-key", endpointUrl, "deployment-in-settings")
        {
            UseV1Api = true,
            DeploymentInQueryString = true,
        };
        var client = new OpenAIClient(settings, http);
        var parameter = new ResponseCreateParameter { Model = "approved-cyber-deployment" };
        parameter.AddUserMessage("Review this patch.");

        var response = await client.ResponseCreateAsync(parameter);

        Assert.AreEqual($"{new Uri(endpointUrl).GetLeftPart(UriPartial.Authority)}/openai/v1/responses", handler.Url);
        Assert.AreEqual("approved-cyber-deployment", (string?)handler.Body?["model"]);
        Assert.IsNull(handler.Body?["access_programs"]);
        Assert.AreEqual("azure-test-key", handler.ApiKey);
        Assert.IsNull(handler.Authorization);
        Assert.AreEqual("Reviewed", response.GetOutputText());
    }

    [TestMethod]
    public async Task V1ChatCompletionsUseTheSameBaseUrl()
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var client = new OpenAIClient(new AzureSettings("azure-test-key", "https://example.services.ai.azure.com/", "unused")
        {
            UseV1Api = true,
        }, http);
        var parameter = new ChatCompletionCreateParameter { Model = "approved-deployment" };
        parameter.AddUserMessage("Review this patch.");

        await client.ChatCompletionCreateAsync(parameter);

        Assert.AreEqual("https://example.services.ai.azure.com/openai/v1/chat/completions", handler.Url);
        Assert.AreEqual("approved-deployment", (string?)handler.Body?["model"]);
    }

    [TestMethod]
    public async Task V1KeepsPaginationQueryParameters()
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var client = new OpenAIClient(new AzureSettings
        {
            ApiKey = "azure-test-key", EndpointUrl = "https://example.openai.azure.com/", UseV1Api = true,
        }, http);
        var parameter = new ResponseInputItemRetrieveParameter { Response_Id = "resp_test" };
        parameter.QueryParameter.Limit = 5;

        await client.ResponseInputItemRetrieveAsync(parameter);

        Assert.AreEqual("https://example.openai.azure.com/openai/v1/responses/resp_test/input_items?limit=5", handler.Url);
    }

    [TestMethod]
    public async Task V1ResponsesSupportStreaming()
    {
        using var handler = new RecordingHandler { Stream = true };
        using var http = new HttpClient(handler);
        var client = new OpenAIClient(new AzureSettings
        {
            ApiKey = "azure-test-key", EndpointUrl = "https://example.openai.azure.com/", UseV1Api = true,
        }, http);
        var parameter = new ResponseCreateParameter { Model = "approved-deployment" };
        var result = new ResponseStreamResult();
        var output = new StringBuilder();

        await foreach (var delta in client.ResponseCreateStreamAsync(parameter, result))
        {
            output.Append(delta);
        }

        Assert.AreEqual("https://example.openai.azure.com/openai/v1/responses", handler.Url);
        Assert.AreEqual("Reviewed", output.ToString());
        Assert.AreEqual(true, (bool?)handler.Body?["stream"]);
    }

    [TestMethod]
    [DataRow(false, "https://example.openai.azure.com/openai/deployments/my-deployment/chat/completions?api-version=2024-10-01-preview")]
    [DataRow(true, "https://example.openai.azure.com/openai/chat/completions?api-version=2024-10-01-preview&deployment=my-deployment")]
    public async Task LegacyAzureRoutingRemainsAvailable(bool deploymentInQueryString, string expectedUrl)
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var settings = new AzureSettings("azure-test-key", "https://example.openai.azure.com", "my-deployment")
        {
            DeploymentInQueryString = deploymentInQueryString,
        };
        var client = new OpenAIClient(settings, http);

        await client.ChatCompletionCreateAsync(new ChatCompletionCreateParameter { Model = "my-deployment" });

        Assert.IsFalse(settings.UseV1Api);
        Assert.AreEqual(expectedUrl, handler.Url);
    }

    [TestMethod]
    [DataRow(ModelNames.Gpt_6_Cyber, "daybreak_red")]
    [DataRow(ModelNames.Gpt_5_6_Cyber, "daybreak_red")]
    [DataRow(ModelNames.Gpt_5_5_Cyber_Preview, "daybreak_red")]
    [DataRow(ModelNames.Gpt_6_Sol, "daybreak_blue")]
    public async Task OpenAIDaybreakSendsTheRequestedProgram(string model, string program)
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var client = new OpenAIClient("openai-test-key", http);

        await client.ResponseCreateAsync(new ResponseCreateParameter
        {
            Model = model,
            Access_Programs = new() { Cyber = program },
            Safety_Identifier = "test-user",
        });

        Assert.AreEqual("https://api.openai.com/v1/responses", handler.Url);
        Assert.AreEqual(model, (string?)handler.Body?["model"]);
        Assert.AreEqual(program, (string?)handler.Body?["access_programs"]?["cyber"]);
        Assert.AreEqual("test-user", (string?)handler.Body?["safety_identifier"]);
        Assert.AreEqual("Bearer openai-test-key", handler.Authorization);
        Assert.IsNull(handler.ApiKey);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Url { get; private set; }
        public JObject? Body { get; private set; }
        public string? ApiKey { get; private set; }
        public string? Authorization { get; private set; }
        public bool Stream { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            Body = request.Content == null ? null : JObject.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
            ApiKey = request.Headers.TryGetValues("api-key", out var values) ? values.Single() : null;
            Authorization = request.Headers.Authorization?.ToString();
            if (Stream)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("event: response.output_text.delta\ndata: {\"type\":\"response.output_text.delta\",\"delta\":\"Reviewed\"}\n\n", Encoding.UTF8, "text/event-stream"),
                };
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                    {"id":"resp_test","output":[{"type":"message","content":[{"type":"output_text","text":"Reviewed"}]}],
                     "choices":[{"message":{"role":"assistant","content":"Reviewed"},"finish_reason":"stop"}]}
                    """, Encoding.UTF8, "application/json"),
            };
        }
    }
}
