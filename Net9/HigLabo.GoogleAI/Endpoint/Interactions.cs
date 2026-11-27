using HigLabo.Core;
using HigLabo.Newtonsoft;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HigLabo.GoogleAI;

public partial class InteractionsCreateParameter : RestApiParameter, IRestApiParameter
{
    string IRestApiParameter.HttpMethod { get; } = "POST";

    public string Model { get; set; } = "";
    public string Agent { get; set; } = "";
    public object? Input { get; set; }
    public string? SystemInstruction { get; set; }
    public List<InteractionTool>? Tools { get; set; }
    public object? ResponseFormat { get; set; }
    /// <summary>For legacy structured output requests. Prefer a text format in ResponseFormat.</summary>
    public string? ResponseMimeType { get; set; }
    public bool? Stream { get; set; }
    public bool? Store { get; set; }
    public bool? Background { get; set; }
    public object? GenerationConfig { get; set; }
    public object? AgentConfig { get; set; }
    public object? Environment { get; set; }
    public string? PreviousInteractionId { get; set; }
    /// <summary>For legacy modality lists. Prefer a format per modality in ResponseFormat.</summary>
    public object? ResponseModalities { get; set; }
    public string? ContinuationToken { get; set; }
    public string? ApiVersion { get; set; }
    public string? ServiceTier { get; set; }
    public InteractionsWebhookConfig? WebhookConfig { get; set; }

    string IRestApiParameter.GetApiPath()
    {
        return "interactions";
    }
    public override object GetRequestBody()
    {
        return new
        {
            model = this.Model.IsNullOrEmpty() ? null : this.Model,
            agent = this.Agent.IsNullOrEmpty() ? null : this.Agent,
            input = this.Input,
            system_instruction = this.SystemInstruction,
            tools = this.Tools,
            response_format = this.GetResponseFormat(),
            stream = this.Stream,
            store = this.Store,
            background = this.Background,
            generation_config = this.GenerationConfig,
            agent_config = this.AgentConfig,
            environment = this.Environment,
            previous_interaction_id = this.PreviousInteractionId,
            continuation_token = this.ContinuationToken,
            service_tier = this.ServiceTier,
            webhook_config = this.WebhookConfig,
        };
    }
    private object? GetResponseFormat()
    {
        if (this.ResponseMimeType == null && (this.ResponseFormat != null || this.ResponseModalities == null))
        {
            return this.ResponseFormat;
        }

        var textFormat = new InteractionTextResponseFormat
        {
            MimeType = this.ResponseMimeType,
            Schema = this.ResponseFormat,
        };
        if (this.ResponseModalities == null)
        {
            return textFormat;
        }

        var modalities = JArray.FromObject(this.ResponseModalities);
        var formats = new List<object>();
        foreach (var modality in modalities.Values<string>())
        {
            var type = modality?.ToLowerInvariant();
            if (type == "text")
            {
                formats.Add(textFormat);
            }
            else if (type is "image" or "audio" or "video")
            {
                formats.Add(new { type });
            }
            else
            {
                throw new ArgumentException($"Unsupported response modality: {modality}", nameof(this.ResponseModalities));
            }
        }
        return formats;
    }

    public void SetInput(string text)
    {
        this.Input = text;
    }
    public void SetInput(params InteractionContent[] content)
    {
        this.Input = content.ToList();
    }
    public void SetInput(IEnumerable<InteractionStep> steps)
    {
        this.Input = steps.ToList();
    }

    internal InteractionsCreateParameter WithStream(bool stream)
    {
        var parameter = (InteractionsCreateParameter)this.MemberwiseClone();
        parameter.Stream = stream;
        return parameter;
    }
}
public class InteractionTextResponseFormat
{
    public string Type => "text";
    [JsonProperty("mime_type")]
    public string? MimeType { get; set; }
    [JsonConverter(typeof(PreserveCaseJsonConverter))]
    public object? Schema { get; set; }
}
public partial class InteractionsGetParameter : RestApiParameter, IRestApiParameter
{
    string IRestApiParameter.HttpMethod { get; } = "GET";

    public string Id { get; set; } = "";
    public bool? Stream { get; set; }
    public string? LastEventId { get; set; }
    public bool? IncludeInput { get; set; }
    public string? ApiVersion { get; set; }

    string IRestApiParameter.GetApiPath()
    {
        var query = GoogleAIQueryString.Create(
            ("stream", this.Stream),
            ("last_event_id", this.LastEventId),
            ("include_input", this.IncludeInput));
        var path = $"interactions/{Uri.EscapeDataString(this.Id)}";
        return query.Length == 0 ? path : $"{path}?{query}";
    }
    internal InteractionsGetParameter WithStream(bool stream)
    {
        var parameter = (InteractionsGetParameter)this.MemberwiseClone();
        parameter.Stream = stream;
        return parameter;
    }
    public override object GetRequestBody()
    {
        return new { };
    }
}
public partial class InteractionsDeleteParameter : RestApiParameter, IRestApiParameter
{
    string IRestApiParameter.HttpMethod { get; } = "DELETE";

    public string Id { get; set; } = "";
    public string? ApiVersion { get; set; }

    string IRestApiParameter.GetApiPath()
    {
        return $"interactions/{Uri.EscapeDataString(this.Id)}";
    }
    public override object GetRequestBody()
    {
        return new { };
    }
}
public partial class InteractionsCancelParameter : RestApiParameter, IRestApiParameter
{
    string IRestApiParameter.HttpMethod { get; } = "POST";

    public string Id { get; set; } = "";
    public string? ApiVersion { get; set; }

    string IRestApiParameter.GetApiPath()
    {
        return $"interactions/{Uri.EscapeDataString(this.Id)}/cancel";
    }
    public override object GetRequestBody()
    {
        return new { };
    }
}
public class InteractionsCreateResponse : InteractionObject
{
}
public class InteractionsGetResponse : InteractionObject
{
}
public class InteractionsDeleteResponse : RestApiResponse
{
}
public class InteractionsCancelResponse : InteractionObject
{
}
public class InteractionObject : RestApiResponse
{
    public string Id { get; set; } = "";
    public new string Object { get; set; } = "";
    public string Model { get; set; } = "";
    public string Agent { get; set; } = "";
    public string Status { get; set; } = "";
    public string Created { get; set; } = "";
    public string Updated { get; set; } = "";
    public List<InteractionStep> Steps { get; init; } = new();
    public InteractionUsage Usage { get; set; } = new();
    [JsonProperty("previous_interaction_id")]
    public string PreviousInteractionId { get; set; } = "";
    [JsonProperty("continuation_token")]
    public string? ContinuationToken { get; set; }

    public string GetOutputText()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var step in this.Steps)
        {
            if (string.Equals(step.Type, "model_output", StringComparison.OrdinalIgnoreCase) == false) { continue; }
            foreach (var item in step.Content)
            {
                if (string.Equals(item.Type, "text", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append(item.Text);
                }
            }
        }
        return sb.ToString();
    }
    public List<InteractionStep> GetFunctionCallList()
    {
        return this.Steps.FindAll(el => string.Equals(el.Type, "function_call", StringComparison.OrdinalIgnoreCase));
    }
}
public class InteractionStep
{
    public string Type { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string Id { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string Name { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty("call_id", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string CallId { get; set; } = "";
    public List<InteractionContent> Content { get; init; } = new();
    public List<InteractionContent> Summary { get; init; } = new();

    public bool ShouldSerializeContent() => this.Content.Count != 0;
    public bool ShouldSerializeSummary() => this.Summary.Count != 0;
    public JToken? Arguments { get; set; }
    public JToken? Result { get; set; }
    [DefaultValue("")]
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string Signature { get; set; } = "";
    [JsonProperty("is_error")]
    public bool? IsError { get; set; }
    [JsonExtensionData]
    private IDictionary<string, JToken>? AdditionalFields { get; set; }
}
public class InteractionContent
{
    public string Type { get; set; } = "";
    public string Text { get; set; } = "";
    public bool ShouldSerializeText() => this.Type == "text" || this.Text.Length != 0;
    [DefaultValue("")]
    [JsonProperty("mime_type", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string MimeType { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string Url { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string Uri { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty("file_uri", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string FileUri { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty("file_name", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string FileName { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string Name { get; set; } = "";
    [DefaultValue("")]
    [JsonProperty("call_id", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string CallId { get; set; } = "";
    public JToken? Data { get; set; }
    public JToken? Arguments { get; set; }
    public JToken? Result { get; set; }
    public JArray? Annotations { get; set; }
    [JsonExtensionData]
    private IDictionary<string, JToken>? AdditionalFields { get; set; }

    public InteractionContent() { }
    public InteractionContent(string text)
    {
        this.Type = "text";
        this.Text = text;
    }
}
public class InteractionUsage
{
    [JsonProperty("input_tokens_by_modality")]
    public List<InteractionModalityTokenCount> InputTokensByModality { get; set; } = new();
    [JsonProperty("output_tokens_by_modality")]
    public List<InteractionModalityTokenCount> OutputTokensByModality { get; set; } = new();
    [JsonProperty("total_cached_tokens")]
    public int TotalCachedTokens { get; set; }
    [JsonProperty("total_input_tokens")]
    public int TotalInputTokens { get; set; }
    [JsonProperty("initial_input_tokens")]
    public int InitialInputTokens { get; set; }
    [JsonProperty("total_output_tokens")]
    public int TotalOutputTokens { get; set; }
    [JsonProperty("total_thought_tokens")]
    public int TotalThoughtTokens { get; set; }
    [JsonProperty("total_tokens")]
    public int TotalTokens { get; set; }
    [JsonProperty("total_tool_use_tokens")]
    public int TotalToolUseTokens { get; set; }
}
public class InteractionModalityTokenCount
{
    public string Modality { get; set; } = "";
    public int Tokens { get; set; }
}
public class InteractionsWebhookConfig
{
    public List<string> Uris { get; init; } = new();
    [JsonProperty("user_metadata")]
    [JsonConverter(typeof(PreserveCaseJsonConverter))]
    public object? UserMetadata { get; set; }
}
public class InteractionStreamResult
{
    public List<InteractionStreamEvent> EventList { get; init; } = new();
    public InteractionObject? Interaction { get; set; }
    public List<InteractionStreamEvent> StepStartList { get; init; } = new();
    public List<InteractionStreamEvent> StepDeltaList { get; init; } = new();
    public List<InteractionStreamEvent> StepStopList { get; init; } = new();
    public string? LastEventId { get; private set; }
    public string? ContinuationToken { get; private set; }
    public string? Status { get; private set; }
    private InteractionUsage? _Usage;

    public void Process(InteractionStreamEvent streamEvent)
    {
        this.EventList.Add(streamEvent);
        if (!string.IsNullOrEmpty(streamEvent.EventId))
        {
            this.LastEventId = streamEvent.EventId;
        }
        if (streamEvent.Interaction != null)
        {
            this.Interaction = streamEvent.Interaction;
        }
        var token = streamEvent.ContinuationToken ?? streamEvent.Interaction?.ContinuationToken;
        if (token != null)
        {
            this.ContinuationToken = token;
        }
        var status = streamEvent.EventType == "interaction.status_update"
            ? streamEvent.Status
            : streamEvent.Interaction?.Status;
        if (!string.IsNullOrEmpty(status))
        {
            this.Status = status;
        }
        var usage = streamEvent.Interaction?.Usage;
        this._Usage = streamEvent.Usage ?? (usage?.TotalTokens > 0 ? usage : this._Usage);
        switch (streamEvent.EventType)
        {
            case "step.start":
                this.StepStartList.Add(streamEvent);
                break;
            case "step.delta":
                this.StepDeltaList.Add(streamEvent);
                break;
            case "step.stop":
                this.StepStopList.Add(streamEvent);
                break;
        }
    }
    public string GetText()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var item in this.StepDeltaList)
        {
            if (string.Equals(item.Delta.Type, "text", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append(item.Delta.Text);
            }
        }
        return sb.ToString();
    }
    public InteractionUsage? GetUsageResult()
    {
        return this._Usage ?? this.Interaction?.Usage;
    }
    public List<InteractionStreamEvent> GetFunctionCallList()
    {
        return this.StepDeltaList.FindAll(el => string.Equals(el.Delta.Type, "function_call", StringComparison.OrdinalIgnoreCase));
    }
}
public class InteractionStreamEvent
{
    [JsonProperty("event_id")]
    public string EventId { get; set; } = "";
    [JsonProperty("event_type")]
    public string EventType { get; set; } = "";
    [JsonProperty("interaction")]
    public InteractionObject? Interaction { get; set; }
    [JsonProperty("interaction_id")]
    public string InteractionId { get; set; } = "";
    [JsonProperty("status")]
    public string Status { get; set; } = "";
    [JsonProperty("continuation_token")]
    public string? ContinuationToken { get; set; }
    [JsonProperty("usage")]
    public InteractionUsage? Usage { get; set; }
    [JsonProperty("error")]
    public InteractionStreamError? Error { get; set; }
    [JsonProperty("index")]
    public int Index { get; set; }
    [JsonProperty("step")]
    public InteractionStep Step { get; set; } = new();
    [JsonProperty("delta")]
    public InteractionStreamDelta Delta { get; set; } = new();
}
public class InteractionStreamDelta : InteractionContent
{
    [JsonProperty("document_uri")]
    public string DocumentUri { get; set; } = "";
    [JsonProperty("start_index")]
    public int? StartIndex { get; set; }
    [JsonProperty("end_index")]
    public int? EndIndex { get; set; }
    [JsonProperty("page_number")]
    public int? PageNumber { get; set; }
    [JsonProperty("is_error")]
    public bool? IsError { get; set; }
    public int? Channels { get; set; }
    [JsonProperty("sample_rate")]
    public int? SampleRate { get; set; }
    public string Resolution { get; set; } = "";
    public JToken? Content { get; set; }
}
public class InteractionStreamError
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
}
public partial class GoogleAIClient
{
    public async ValueTask<InteractionsCreateResponse> InteractionsCreateAsync(InteractionsCreateParameter parameter)
    {
        return await this.InteractionsCreateAsync(parameter, CancellationToken.None);
    }
    public async ValueTask<InteractionsCreateResponse> InteractionsCreateAsync(InteractionsCreateParameter parameter, CancellationToken cancellationToken)
    {
        return await this.SendJsonAsync<InteractionsCreateParameter, InteractionsCreateResponse>(
            parameter.Stream == true ? parameter.WithStream(false) : parameter, cancellationToken);
    }
    public async ValueTask<InteractionsGetResponse> InteractionsGetAsync(InteractionsGetParameter parameter)
    {
        return await this.InteractionsGetAsync(parameter, CancellationToken.None);
    }
    public async ValueTask<InteractionsGetResponse> InteractionsGetAsync(InteractionsGetParameter parameter, CancellationToken cancellationToken)
    {
        return await this.SendJsonAsync<InteractionsGetParameter, InteractionsGetResponse>(
            parameter.Stream == true ? parameter.WithStream(false) : parameter, cancellationToken);
    }
    public async ValueTask<InteractionsDeleteResponse> InteractionsDeleteAsync(InteractionsDeleteParameter parameter)
    {
        return await this.InteractionsDeleteAsync(parameter, CancellationToken.None);
    }
    public async ValueTask<InteractionsDeleteResponse> InteractionsDeleteAsync(InteractionsDeleteParameter parameter, CancellationToken cancellationToken)
    {
        return await this.SendJsonAsync<InteractionsDeleteParameter, InteractionsDeleteResponse>(parameter, cancellationToken);
    }
    public async ValueTask<InteractionsCancelResponse> InteractionsCancelAsync(InteractionsCancelParameter parameter)
    {
        return await this.InteractionsCancelAsync(parameter, CancellationToken.None);
    }
    public async ValueTask<InteractionsCancelResponse> InteractionsCancelAsync(InteractionsCancelParameter parameter, CancellationToken cancellationToken)
    {
        return await this.SendJsonAsync<InteractionsCancelParameter, InteractionsCancelResponse>(parameter, cancellationToken);
    }
    public async IAsyncEnumerable<string> InteractionsCreateStreamAsync(InteractionsCreateParameter parameter)
    {
        await foreach (var item in this.GetStreamAsync(parameter, null, CancellationToken.None))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> InteractionsCreateStreamAsync(InteractionsCreateParameter parameter, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetStreamAsync(parameter, null, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> InteractionsCreateStreamAsync(InteractionsCreateParameter parameter, InteractionStreamResult result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetStreamAsync(parameter, result, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> InteractionsGetStreamAsync(InteractionsGetParameter parameter, InteractionStreamResult result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetStreamAsync(parameter, result, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<InteractionStreamEvent> GetInteractionStreamEventAsync(InteractionsCreateParameter parameter, InteractionStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetInteractionStreamEventAsync<InteractionsCreateParameter>(parameter.WithStream(true), result, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<InteractionStreamEvent> GetInteractionStreamEventAsync(InteractionsGetParameter parameter, InteractionStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetInteractionStreamEventAsync<InteractionsGetParameter>(parameter.WithStream(true), result, cancellationToken))
        {
            yield return item;
        }
    }
    private async IAsyncEnumerable<InteractionStreamEvent> GetInteractionStreamEventAsync<TParameter>(TParameter parameter, InteractionStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
        where TParameter : RestApiParameter, IRestApiParameter
    {
        var eventName = "";
        await foreach (var line in this.GetStreamAsync(parameter, cancellationToken))
        {
            if (line.IsEvent())
            {
                eventName = line.GetText();
            }
            if (line.IsData())
            {
                var text = line.GetText();
                if (string.Equals(text, "[DONE]", StringComparison.OrdinalIgnoreCase)) { continue; }

                var streamEvent = this.JsonConverter.DeserializeObject<InteractionStreamEvent>(text);
                if (streamEvent == null) { continue; }
                if (streamEvent.EventType.IsNullOrEmpty())
                {
                    streamEvent.EventType = eventName;
                }
                eventName = "";
                result?.Process(streamEvent);
                yield return streamEvent;
            }
        }
    }
    public async IAsyncEnumerable<string> GetStreamAsync(InteractionsCreateParameter parameter, InteractionStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var streamEvent in this.GetInteractionStreamEventAsync(parameter, result, cancellationToken))
        {
            if (string.Equals(streamEvent.EventType, "step.delta", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(streamEvent.Delta.Type, "text", StringComparison.OrdinalIgnoreCase))
            {
                yield return streamEvent.Delta.Text;
            }
        }
    }
    public async IAsyncEnumerable<string> GetStreamAsync(InteractionsGetParameter parameter, InteractionStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var streamEvent in this.GetInteractionStreamEventAsync(parameter, result, cancellationToken))
        {
            if (string.Equals(streamEvent.EventType, "step.delta", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(streamEvent.Delta.Type, "text", StringComparison.OrdinalIgnoreCase))
            {
                yield return streamEvent.Delta.Text;
            }
        }
    }
}
