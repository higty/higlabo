using HigLabo.Core;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;

namespace HigLabo.GoogleAI;

public partial class ModelsGenerateContentParameter : RestApiParameter, IRestApiParameter, IContentsProperty
{
    string IRestApiParameter.HttpMethod { get; } = "POST";

    public string Model { get; set; } = "";
    public List<Content> Contents { get; init; } = new();
    public List<Tool>? Tools { get; set; } 
    public ToolConfig? ToolConfig { get; set; }
    public string? CachedContent { get; set; }
    public List<SafetySetting>? SafetySettings { get; set; }
    public Content? SystemInstruction { get; set; }
    public GenerationConfiguration? GenerationConfig { get; set; }
    public string? ServiceTier { get; set; }
    public string? ContinuationToken { get; set; }
    public bool Stream { get; set; } = true;

    string IRestApiParameter.GetApiPath()
    {
        if (this.Stream)
        {
            return $"models/{this.Model}:streamGenerateContent";
        }
        return $"models/{this.Model}:generateContent";
    }
    public override object GetRequestBody()
    {
        return new
        {
            contents = this.Contents,
            tools = this.Tools,
            toolConfig = this.ToolConfig,
            cachedContent = this.CachedContent,
            systemInstruction = this.SystemInstruction,
            safetySettings = this.SafetySettings,
            generationConfig = this.GenerationConfig,
            serviceTier = this.ServiceTier,
            continuationToken = this.ContinuationToken,
        };
    }

    internal ModelsGenerateContentParameter WithStream(bool stream)
    {
        var parameter = (ModelsGenerateContentParameter)this.MemberwiseClone();
        parameter.Stream = stream;
        return parameter;
    }
}
public class ModelsGenerateContentObject
{
    public List<Candidate> Candidates { get; init; } = new();
    public UsageMetadata UsageMetadata { get; set; } = new();
    public InputFeedback? PromptFeedback { get; set; }
    public string? ModelVersion { get; set; }
    public string? ResponseId { get; set; }
}
public class ModelsGenerateContentResponse : RestApiResponse
{
    public List<Candidate> Candidates { get; init; } = new();
    public UsageMetadata UsageMetadata { get; set; } = new();
    public InputFeedback? PromptFeedback { get; set; }
    public string? ModelVersion { get; set; }
    public string? ResponseId { get; set; }
}

public partial class GoogleAIClient
{
    public async ValueTask<ModelsGenerateContentResponse> GenerateContentAsync(ModelsGenerateContentParameter parameter)
    {
        return await this.GenerateContentAsync(parameter, CancellationToken.None);
    }
    public async ValueTask<ModelsGenerateContentResponse> GenerateContentAsync(ModelsGenerateContentParameter parameter, CancellationToken cancellationToken)
    {
        return await this.SendJsonAsync<ModelsGenerateContentParameter, ModelsGenerateContentResponse>(
            parameter.Stream ? parameter.WithStream(false) : parameter, cancellationToken);
    }

    public async IAsyncEnumerable<string> GenerateContentStreamAsync(string message, string model)
    {
        var p = new ModelsGenerateContentParameter();
        p.AddUserMessage(message);
        p.Model = model;
        p.Stream = true;
        await foreach (var item in this.GetStreamAsync(p, null, CancellationToken.None))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> GenerateContentStreamAsync(string message, string model, GenerateContentStreamResult result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var p = new ModelsGenerateContentParameter();
        p.AddUserMessage(message);
        p.Model = model;
        p.Stream = true;
        await foreach (var item in this.GetStreamAsync(p, result, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> GenerateContentStreamAsync(string message, string model, int maxOutputTokens, GenerateContentStreamResult result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var p = new ModelsGenerateContentParameter();
        p.AddUserMessage(message);
        p.Model = model;
        p.GenerationConfig = new();
        p.GenerationConfig.MaxOutputTokens = maxOutputTokens;
        p.Stream = true;
        await foreach (var item in this.GetStreamAsync(p, result, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> GenerateContentStreamAsync(ModelsGenerateContentParameter parameter)
    {
        await foreach (var item in this.GetStreamAsync(parameter, null, CancellationToken.None))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> GenerateContentStreamAsync(ModelsGenerateContentParameter parameter, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetStreamAsync(parameter, null, cancellationToken))
        {
            yield return item;
        }
    }
    public async IAsyncEnumerable<string> GenerateContentStreamAsync(ModelsGenerateContentParameter parameter, GenerateContentStreamResult result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in this.GetStreamAsync(parameter, result, cancellationToken))
        {
            yield return item;
        }
    }

    public async IAsyncEnumerable<ServerSentEventLine> GetStreamAsync<TParameter>(TParameter parameter, [EnumeratorCancellation] CancellationToken cancellationToken)
        where TParameter : RestApiParameter, IRestApiParameter
    {
        var req = this.CreateRequestMessage(parameter);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var requestBodyText = "";
        if (req.Method == HttpMethod.Post)
        {
            requestBodyText = this.JsonConverter.SerializeObject(parameter.GetRequestBody());
            req.Content = new StringContent(requestBodyText, Encoding.UTF8, new MediaTypeHeaderValue("application/json"));
        }

        Debug.WriteLine(requestBodyText);
        var res = await this.SendRequestAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (res.IsSuccessStatusCode == false)
        {
            var responseBodyText = await res.Content.ReadAsStringAsync();
            var errorRes = this.JsonConverter.DeserializeObject<GoogleAIServerErrorResponse>(responseBodyText);
            throw new GoogleAIServerException(parameter, req, requestBodyText, res, responseBodyText, errorRes);
        }

        using (res)
        {
            using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
            var sseProcessor = new ServerSentEventProcessor(stream);
            await foreach (var line in sseProcessor.Process(cancellationToken))
            {
                yield return line;
            }
        }
    }
    public async IAsyncEnumerable<string> GetStreamAsync(ModelsGenerateContentParameter parameter, GenerateContentStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var candidate in this.GetCandidateStreamAsync(parameter, result, cancellationToken))
        {
            foreach (var part in candidate.Content.Parts)
            {
                yield return part.ToString();
            }
        }
    }
    public async IAsyncEnumerable<Candidate> GetCandidateStreamAsync(ModelsGenerateContentParameter parameter, GenerateContentStreamResult? result, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var line in this.GetStreamAsync(parameter.Stream ? parameter : parameter.WithStream(true), cancellationToken))
        {
            if (line.IsData())
            {
                var text = line.GetText();
                if (string.Equals(text, "[DONE]", StringComparison.OrdinalIgnoreCase)) { continue; }

                var o = this.JsonConverter.DeserializeObject<ModelsGenerateContentObject>(text);
                if (o != null)
                {
                    result?.Process(o);
                    foreach (var candidate in o.Candidates)
                    {
                        yield return candidate;
                    }
                }
            }
        }
    }

}
