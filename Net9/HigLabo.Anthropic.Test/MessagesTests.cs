using System.Net;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HigLabo.Anthropic.Test;

[TestClass]
public class MessagesTests
{
    [TestMethod]
    public async Task SendsCurrentRequestAndReadsTextToolAndUsage()
    {
        using var handler = new ResponseHandler();
        using var httpClient = new HttpClient(handler);
        var client = new AnthropicClient(new AnthropicSettings("test-key"), httpClient);
        // Removed fields must be absent even when a caller includes nulls in JSON.
        ((AnthropicJsonConverter)client.JsonConverter).SerializeSetting.NullValueHandling = NullValueHandling.Include;
        var parameter = CreateParameter();

        var response = await client.MessagesAsync(parameter);

        AssertCurrentRequest(handler, false);
        Assert.AreEqual("get_weather", (string?)handler.Body!["tools"]?[0]?["name"]);
        Assert.AreEqual("string", (string?)handler.Body["tools"]?[0]?["input_schema"]?["properties"]?["CityName"]?["type"]);
        Assert.AreEqual("any", (string?)handler.Body["tool_choice"]?["type"]);
        Assert.AreEqual("Hello", response.Content[0].Text);
        Assert.AreEqual("tool_use", response.GetStopReason());
        var function = response.GetFunctionCall()!;
        Assert.AreEqual("get_weather", function.Name);
        Assert.AreEqual("Tokyo", (string?)JObject.Parse(function.Arguments)["CityName"]);
        Assert.AreEqual(15, response.Usage.GetTotalInputTokens());
        Assert.AreEqual(7, response.Usage.Output_Tokens);
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task StreamingOverloadsSetStreamAndSendCurrentVersion(int overload)
    {
        using var handler = new ResponseHandler();
        using var httpClient = new HttpClient(handler);
        var client = new AnthropicClient(new AnthropicSettings("test-key"), httpClient);
        var parameter = CreateParameter();
        parameter.Stream = false;
        var result = new MessagesStreamResult();
        var stream = overload switch
        {
            0 => client.MessagesStreamAsync(parameter),
            1 => client.MessagesStreamAsync(parameter, CancellationToken.None),
            _ => client.MessagesStreamAsync(parameter, result, CancellationToken.None),
        };
        var text = new StringBuilder();
        await foreach (var item in stream)
        {
            text.Append(item);
        }

        AssertCurrentRequest(handler, true);
        Assert.AreEqual("Hello", text.ToString());
        if (overload == 2)
        {
            Assert.IsTrue(result.IsComplete);
            Assert.AreEqual("Hello", result.GetText());
            Assert.AreEqual("end_turn", result.GetStopReason());
            Assert.AreEqual(15, result.GetUsageResult()!.GetTotalInputTokens());
            Assert.AreEqual(7, result.GetUsageResult()!.Output_Tokens);
        }
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ExplicitApiVersionAndBetaHeadersArePreserved(bool stream)
    {
        using var handler = new ResponseHandler();
        using var httpClient = new HttpClient(handler);
        var settings = new AnthropicSettings("test-key") { Version = "2023-06-01", BetaVersion = "test-beta" };
        var client = new AnthropicClient(settings, httpClient);
        if (stream)
        {
            await foreach (var item in client.MessagesStreamAsync(CreateParameter())) { }
        }
        else
        {
            await client.MessagesAsync(CreateParameter());
        }

        Assert.AreEqual("2023-06-01", handler.Version);
        Assert.AreEqual("test-beta", handler.BetaVersion);
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ApiValidationErrorsAreAvailableToCaller(bool stream)
    {
        using var handler = new ResponseHandler { RejectRequest = true };
        using var httpClient = new HttpClient(handler);
        var client = new AnthropicClient(new AnthropicSettings("test-key"), httpClient);
        var error = await Assert.ThrowsExceptionAsync<AnthropicServerException>(async () =>
        {
            if (stream)
            {
                await foreach (var item in client.MessagesStreamAsync(CreateParameter())) { }
            }
            else
            {
                await client.MessagesAsync(CreateParameter());
            }
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, error.Response.StatusCode);
        Assert.AreEqual("invalid_request_error", error.Error.Type);
        Assert.AreEqual("thread_not_found", error.Error.Details?.Error_Code);
        Assert.AreEqual("Invalid content for message role", error.Message);
        Assert.AreEqual("2026-10-21", error.Request.Headers.GetValues("anthropic-version").Single());
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SendsCurrentModelOptionsAndContinuesThread(bool stream)
    {
        using var handler = new ResponseHandler();
        using var httpClient = new HttpClient(handler);
        var settings = new AnthropicSettings("test-key") { BetaVersion = "message-threads-2026-08-12" };
        var client = new AnthropicClient(settings, httpClient);
        ((AnthropicJsonConverter)client.JsonConverter).SerializeSetting.NullValueHandling = NullValueHandling.Include;
        var parameter = new MessagesParameter
        {
            Model = ModelNames.ClaudeFable5_2,
            System = "Answer briefly.",
            Tools = [new AnthropicTool("get_weather", "Get weather")],
            Output_Config = new { effort = "low" },
            Cache_Control = new { type = "ephemeral" },
            Speed = "fast",
            Thread = new MessageThread("create"),
        };
        parameter.AddUserMessage("Hello");
        var first = await client.MessagesAsync(parameter);
        Assert.AreEqual("claude-fable-5-2", (string?)handler.Body!["model"]);
        Assert.AreEqual("Answer briefly.", (string?)handler.Body["system"]);
        Assert.IsNotNull(handler.Body["tools"]);
        Assert.AreEqual("create", (string?)handler.Body["thread"]?["type"]);
        Assert.IsNull(((JObject)handler.Body["thread"]!).Property("previous_message_id"));
        Assert.AreEqual("fast", first.Usage.Speed);
        Assert.AreEqual("signed-thinking", first.Content[2].Signature);

        parameter.Thread = new MessageThread("continue", first.Id);
        parameter.Messages.Clear();
        parameter.AddUserMessage("Follow-up");
        if (stream)
        {
            var result = new MessagesStreamResult();
            await foreach (var item in client.MessagesStreamAsync(parameter, result, CancellationToken.None)) { }
            Assert.IsTrue(result.IsComplete);
            Assert.AreEqual("msg_test", result.Message?.Id);
            Assert.AreEqual("fast", result.GetUsageResult()?.Speed);
            Assert.AreEqual("signed-thinking", result.DeltaList.Single(el => el.Delta.Type == "signature_delta").Delta.Signature);
        }
        else
        {
            await client.MessagesAsync(parameter);
        }

        Assert.AreEqual(settings.BetaVersion, handler.BetaVersion);
        Assert.AreEqual("fast", (string?)handler.Body!["speed"]);
        Assert.AreEqual("low", (string?)handler.Body["output_config"]?["effort"]);
        Assert.AreEqual("ephemeral", (string?)handler.Body["cache_control"]?["type"]);
        Assert.AreEqual("continue", (string?)handler.Body["thread"]?["type"]);
        Assert.AreEqual(first.Id, (string?)handler.Body["thread"]?["previous_message_id"]);
        Assert.IsNull(handler.Body.Property("system"));
        Assert.IsNull(handler.Body.Property("tools"));
        Assert.AreEqual("Follow-up", (string?)handler.Body["messages"]?.Single()["content"]);
    }

    [DataTestMethod]
    [DataRow(ModelNames.ClaudeFable5_2, "58.2")]
    [DataRow(ModelNames.ClaudeMythos5_2, "58.2")]
    [DataRow(ModelNames.ClaudeFable5_1, "72.75")]
    [DataRow(ModelNames.ClaudeMythos5_1, "72.75")]
    [DataRow(ModelNames.ClaudeOpus5_5, "29.2")]
    [DataRow(ModelNames.ClaudeSonnet5_5, "14.6")]
    public void CurrentModelsHaveExpectedOutputLimitAndTokenPrices(string model, string price)
    {
        var parameter = new MessagesParameter { Model = model };
        parameter.SetMaxTokens();
        var usage = new MessageUsage
        {
            Input_Tokens = 1_000_000,
            Cache_Creation_Input_Tokens = 1_000_000,
            Cache_Read_Input_Tokens = 1_000_000,
            Output_Tokens = 1_000_000,
        };

        var expected = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);
        Assert.AreEqual(128_000, parameter.Max_Tokens);
        Assert.AreEqual(expected, ModelNames.CalculateCost(model, usage));
        if (model is ModelNames.ClaudeFable5_2 or ModelNames.ClaudeMythos5_2 or ModelNames.ClaudeOpus5_5)
        {
            usage.Speed = "fast";
            Assert.AreEqual(expected * 2, ModelNames.CalculateCost(model, usage));
        }
    }

    [TestMethod]
    public void HaikuPricingThresholdIncludesCacheReadsAndWrites()
    {
        var parameter = new MessagesParameter { Model = ModelNames.ClaudeHaiku5_5 };
        parameter.SetMaxTokens();
        Assert.AreEqual(128_000, parameter.Max_Tokens);

        var usage = new MessageUsage
        {
            Input_Tokens = 90_000,
            Cache_Creation_Input_Tokens = 5_000,
            Cache_Read_Input_Tokens = 5_000,
            Output_Tokens = 1_000,
        };
        Assert.AreEqual(0.010175m, ModelNames.CalculateCost(parameter.Model, usage));

        usage.Cache_Read_Input_Tokens++;
        Assert.AreEqual(0.05087505m, ModelNames.CalculateCost(parameter.Model, usage));
    }

    private static MessagesParameter CreateParameter()
    {
        var parameter = new MessagesParameter { Model = ModelNames.ClaudeSonnet4_6, Max_Tokens = 2048 };
        parameter.AddUserMessage("What is the weather in Tokyo?");
        parameter.AddAssistantMessage("I will check.");
        parameter.AddUserMessage("Please check the current weather.");
        parameter.Tools = new()
        {
            new AnthropicTool("get_weather", "Get weather")
            {
                Input_Schema = new { type = "object", properties = new { CityName = new { type = "string" } } },
            },
        };
        parameter.Tool_Choice = new { type = "any" };
        return parameter;
    }

    private static void AssertCurrentRequest(ResponseHandler handler, bool stream)
    {
        Assert.AreEqual("https://api.anthropic.com/v1/messages", handler.Url);
        Assert.AreEqual(HttpMethod.Post, handler.Method);
        Assert.AreEqual("2026-10-21", handler.Version);
        Assert.AreEqual("test-key", handler.ApiKey);
        Assert.IsNull(handler.BetaVersion);
        Assert.AreEqual("application/json", handler.ContentType);
        var body = handler.Body!;
        Assert.AreEqual("claude-sonnet-4-6", (string?)body["model"]);
        Assert.AreEqual(2048, (int?)body["max_tokens"]);
        Assert.AreEqual("user", (string?)body["messages"]?[0]?["role"]);
        Assert.AreEqual("assistant", (string?)body["messages"]?[1]?["role"]);
        Assert.IsNull(body.Property("temperature"));
        Assert.IsNull(body.Property("top_p"));
        Assert.IsNull(body.Property("top_k"));
        Assert.AreEqual(stream, (bool?)body["stream"] ?? false);
        if (stream) { Assert.AreEqual("text/event-stream", handler.Accept); }
    }

    private sealed class ResponseHandler : HttpMessageHandler
    {
        public bool RejectRequest { get; init; }
        public JObject? Body { get; private set; }
        public string? Url { get; private set; }
        public HttpMethod? Method { get; private set; }
        public string? Version { get; private set; }
        public string? BetaVersion { get; private set; }
        public string? ApiKey { get; private set; }
        public string? ContentType { get; private set; }
        public string? Accept { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            Method = request.Method;
            Version = request.Headers.GetValues("anthropic-version").Single();
            BetaVersion = request.Headers.TryGetValues("anthropic-beta", out var beta) ? beta.Single() : null;
            ApiKey = request.Headers.GetValues("x-api-key").Single();
            ContentType = request.Content!.Headers.ContentType?.MediaType;
            Accept = request.Headers.Accept.FirstOrDefault()?.MediaType;
            Body = JObject.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
            if (RejectRequest)
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"type":"error","error":{"type":"invalid_request_error","message":"Invalid content for message role","details":{"error_code":"thread_not_found"}}}""", Encoding.UTF8, "application/json"),
                };
            }
            var stream = (bool?)Body["stream"] == true;
            var body = stream ? StreamResponse : MessageResponse;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, stream ? "text/event-stream" : "application/json"),
            };
        }
    }

    private const string MessageResponse = """
        {"id":"msg_test","type":"message","role":"assistant","model":"claude-sonnet-4-6",
         "content":[{"type":"text","text":"Hello"},{"type":"tool_use","id":"tool_test","name":"get_weather","input":{"CityName":"Tokyo"}},{"type":"thinking","thinking":"Thinking","signature":"signed-thinking"}],
         "stop_reason":"tool_use","stop_sequence":null,
         "usage":{"input_tokens":10,"cache_creation_input_tokens":3,"cache_read_input_tokens":2,"output_tokens":7,"speed":"fast"}}
        """;

    private const string StreamResponse = """
        event: message_start
        data: {"type":"message_start","message":{"id":"msg_test","type":"message","role":"assistant","content":[],"model":"claude-sonnet-4-6","stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":10,"cache_creation_input_tokens":3,"cache_read_input_tokens":2,"output_tokens":0,"speed":"fast"}}}

        event: content_block_start
        data: {"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"Hello"}}

        event: content_block_stop
        data: {"type":"content_block_stop","index":0}

        event: content_block_start
        data: {"type":"content_block_start","index":1,"content_block":{"type":"thinking","thinking":"","signature":""}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":1,"delta":{"type":"signature_delta","signature":"signed-thinking"}}

        event: content_block_stop
        data: {"type":"content_block_stop","index":1}

        event: message_delta
        data: {"type":"message_delta","delta":{"stop_reason":"end_turn","stop_sequence":null},"usage":{"output_tokens":7}}

        event: message_stop
        data: {"type":"message_stop"}


        """;
}
