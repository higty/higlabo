# HigLabo.GoogleAI

Install the `HigLabo.GoogleAI` NuGet package and pass a Gemini authorization API key to `GoogleAIClient`. See the [Gemini API key guide](https://ai.google.dev/gemini-api/docs/api-key).

## Interactions API

```csharp
using HigLabo.GoogleAI;

var client = new GoogleAIClient(Environment.GetEnvironmentVariable("GEMINI_API_KEY")!);
var request = new InteractionsCreateParameter
{
    Model = ModelNames.Gemini_4_Hydrogen,
    GenerationConfig = new { thinking_level = "medium" },
};
request.SetInput("Explain how a solar panel works in two sentences.");

var response = await client.InteractionsCreateAsync(request);
Console.WriteLine(response.GetOutputText());
```

Use `InteractionTextResponseFormat` with `MimeType = "application/json"` and a JSON schema for structured output. For image, audio, or video output, pass the corresponding format object or array to `ResponseFormat` using the REST field names. See the [Interactions API reference](https://aistudio.google.com/api-reference/interactions-api).

Interactions uses `v1beta` by default. To use stable features on `/v1/`, set `GoogleAISettings.InteractionsApiVersion` or the request's `ApiVersion` to `"v1"`. See [API versions](https://aistudio.google.com/api-reference/api-versions).

For streamed responses, pass an `InteractionStreamResult` to `InteractionsCreateStreamAsync`. Use its `LastEventId` with `InteractionsGetStreamAsync` to resume an interrupted stream. If the response status is `requires_continuation`, send another create request with its interaction ID and `ContinuationToken`. See the [long decode guide](https://aistudio.google.com/docs/long-decode).

## GenerateContent API

Use `GenerationConfiguration.ThinkingConfig.ThinkingLevel` with model-supported values such as `"MEDIUM"` or `"XHIGH"`. When replaying a tool call, keep the model's original content parts and thought signatures, and set `FunctionResponse.Id` to the corresponding `FunctionCall.Id`. See the [GenerateContent API reference](https://aistudio.google.com/api-reference/generate-content).

More examples are in the [sample console app](https://github.com/higty/higlabo/blob/master/Net9/HigLabo.GoogleAI.SampleConsoleApp/GoogleAIClientPlayground.cs).