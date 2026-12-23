Release note
2026-12-12 updated. Added GPT-6.3 Astra, standard text-token cost estimates, persistent reasoning, native audio input and hosted video understanding. Updated Astra samples.
2026-11-20 updated. Added GPT-Live-1.1 and Live WebRTC session creation with voice, delegation and wake-policy configuration.
2026-11-18 updated. Added GPT-6.2 Astra/Sol model constants and standard text-token cost estimates, including cache writes and long-context rates. Updated the Astra/Sol examples to GPT-6.2.
2026-11-07 updated. Added GPT-6.1 Terra, GPT-6 Cyber/Rosalind and GPT Image 2.6 model constants; current Responses and image API options; compaction, token counting and response cancellation; JSON image editing; 12-hour cache pricing.
2026-09-30 updated. Added current model names, Responses reasoning/cache controls, configuration updates and cache-aware token cost estimates.
2025-03-14 Support Responses API endpoint, and web search, file search and more.
※Breaking change. The endpoint of ChatCompletions are all changed to ChatCompletionCreate. Please see latest sample code. https://github.com/higty/higlabo/blob/master/Net9/HigLabo.OpenAI.SampleConsoleApp/OpenAIPlayground.cs
2025-10-08 updated. Support video generation by Sora2.
2025-08-24 updated. Support conversation, eval, certificate endpoints.

You can see sample code with latest library at
https://github.com/higty/higlabo/blob/master/Net9/HigLabo.OpenAI.SampleConsoleApp/OpenAIPlayground.cs

How to use?
Download via Nuget. Please search by HigLabo.OpenAI

All source code is 
https://github.com/higty/higlabo
Search HigLabo.OpenAI in this repository.

## API updates checked on 2026-11-07

The active implementation is under `Net9/HigLabo.OpenAI` and targets .NET 8, 9 and 10. Earlier framework copies are not updated by this change.

- `ResponseCompactAsync` calls `POST /responses/compact`. Preserve its entire output window with `ResponseInput.FromItems(compacted.Output)` before the next request. This retains encrypted compaction items, messages and unknown fields.
- `ResponseInputTokensAsync` calls `POST /responses/input_tokens` without generating a response.
- `ResponseCancelAsync` returns the cancelled response. The existing `ResponseCcancelAsync` spelling remains available and now also exposes the response body.
- `ResponseCreateParameter` supports `Context_Management`, image context compression, Cyber access programs and object-valued tool choices. Cache diagnostics, background/completion metadata, root-level function calls and encrypted reasoning/compaction items are available in response models.
- Tool models include namespaces, tool search, custom, computer, shell, apply-patch and image-generation tools. Function tools support deferred loading, asynchronous calls, allowed callers and output schemas.
- Chat Completions supports prompt-cache options/retention and object-valued tool choices. Service tiers remain strings, including `ultrafast` where the selected model supports it.

`Tool_Choice` is now `object?` in Responses and Chat Completions. Existing string assignments such as `"auto"` remain valid; code reading it into a string must cast or pattern-match. `ResponseStreamOutputItem.OutputItem.Pending_Safety_Checks` is now a list, matching the API's array. Recompile consumers against these updated public types.

```csharp
var compacted = await client.ResponseCompactAsync(new ResponseCompactParameter
{
    Model = ModelNames.Gpt_6_1_Terra,
    Input = previousInput,
});
var next = new ResponseCreateParameter
{
    Model = ModelNames.Gpt_6_1_Terra,
    Input = ResponseInput.FromItems(compacted.Output),
    Context_Management = new() { new() { Compact_Threshold = 200_000 } },
    Prompt_Cache_Options = new() { Ttl = "12h" },
};
next.AddUserMessage("Continue the task.");
var response = await client.ResponseCreateAsync(next);
```

GPT Image 2.6 requests support `Complexity`, `Frame_Count`, `Frame_Duration_Ms` and `Svg`. Use `Output_Format = "gif"` for animations or `"svg"` for SVG; model/project access and format-specific restrictions apply. Use `ImagesEditsJsonParameter` to edit image URLs, data URLs or uploaded file IDs, with optional `Markup` or `Mask`. Existing multipart editing supports uploaded `Markup` as well.

```csharp
var edited = await client.ImagesEditsAsync(new ImagesEditsJsonParameter
{
    Model = ModelNames.Gpt_Image_2_6_Sunburst,
    Prompt = "Follow the marked areas.",
    Images = new() { new() { File_Id = "file_uploaded_image" } },
    Markup = new() { Image_Url = "https://example.com/markup.png" },
    Complexity = "high",
});
```

`ModelNames.CalculateCost(model, usage, "12h")` uses 12-hour cache-write rates. The existing overload assumes `30m`. GPT-6.1 Terra and current GPT-5.6 Terra/Luna standard text rates are included, with long-context adjustments for the documented GPT-5.4/5.5/5.6/6 models. Service tiers, pro mode, regional surcharges, tools and non-text charges require separate accounting. Cyber/Rosalind and new image model constants do not imply account access or a text-price estimate.

The 2026-11-07 update covers the existing Responses, Chat Completions and image REST/SSE surfaces. Live WebRTC session creation is described below. Dedicated Agents and Decisions clients and Responses WebSocket transport are not implemented.

## GPT-Live-1.1

Use `ModelNames.Gpt_Live_1_1` with `LiveSessionCreateAsync` to exchange a WebRTC peer's SDP offer for a session ID and SDP answer. Voice, initial history, backend delegation and speech-triggered wake settings are configured inside `Session`.

```csharp
var parameter = new LiveSessionCreateParameter
{
    Session = new()
    {
        Model = ModelNames.Gpt_Live_1_1,
        Instructions = "Speak Japanese. Ask the backend for current information.",
        Audio = new() { Output = new() { Voice = "marin" } },
        Delegation = new()
        {
            Type = "responses",
            Responses = new()
            {
                Model = ModelNames.Gpt_6_Luna,
                Tools = new() { new WebSearchTool() },
            },
        },
    },
    Transport = new() { Sdp = sdpOffer },
};
var created = await client.LiveSessionCreateAsync(parameter, cancellationToken);
var sessionId = created.Session.Id;
var sdpAnswer = created.Transport.Sdp;
```

Your WebRTC peer handles microphone capture, playback and data-channel events. Apply `sdpAnswer` as its remote description and wait for `session.started`. At the end, send `session.close` and wait for `session.closed` to obtain final usage before closing the peer. The C# API implements the server's session-creation exchange. Follow the [WebRTC quickstart](https://developers.openai.com/api/docs/guides/voice-webrtc?api=live) for the peer and [session guide](https://developers.openai.com/api/docs/guides/live-conversations) for events.

Voice duration costs $0.05 per active minute and $0.02 per standby minute. Backend model and tool charges are separate. `CalculateCost` accepts text-token usage and returns `null` for Live models. See the [GPT-Live-1.1 model](https://developers.openai.com/api/docs/models/gpt-live-1.1) and [delegation guide](https://developers.openai.com/api/docs/guides/live-delegation).

Official references:

- [API changelog](https://developers.openai.com/api/docs/changelog)
- [Responses create](https://developers.openai.com/api/reference/resources/responses/methods/create)
- [Compaction](https://developers.openai.com/api/docs/guides/compaction)
- [Input token counts](https://developers.openai.com/api/reference/resources/responses/subresources/input_tokens/methods/count)
- [Image generation](https://developers.openai.com/api/reference/resources/images/methods/generate)
- [Image editing](https://developers.openai.com/api/reference/resources/images/methods/edit)
- [Pricing](https://developers.openai.com/api/docs/pricing)

## Trusted-access models and Azure Foundry

Model constants include `Gpt_6_Cyber`, `Gpt_5_6_Cyber`, `Gpt_5_5_Cyber_Preview` and `Gpt_6_Rosalind`. Access depends on the provider's approval and the selected model. `Gpt_5_5_Cyber_Preview` requires existing OpenAI approval and retires on February 1, 2027.

For Azure OpenAI and Foundry's OpenAI-compatible v1 endpoint, set `AzureSettings.UseV1Api = true` and assign the approved deployment name to `Model`. `EndpointUrl` accepts the resource root or its full `/openai/v1/` URL, using either `openai.azure.com` or `services.ai.azure.com`.

```csharp
var client = new OpenAIClient(new AzureSettings
{
    ApiKey = azureApiKey,
    EndpointUrl = "https://YOUR-RESOURCE-NAME.services.ai.azure.com/",
    UseV1Api = true,
});
var parameter = new ResponseCreateParameter { Model = approvedDeploymentName };
parameter.AddUserMessage("Explain how to validate a security patch in an authorized test environment.");
var response = await client.ResponseCreateAsync(parameter);
Console.WriteLine(response.GetOutputText());
```

V1 requests use `/openai/v1/responses` or `/openai/v1/chat/completions` with the Azure `api-key` header. The deployment is selected by the request body. The legacy Azure API remains available with `UseV1Api = false`.

For the direct OpenAI Responses API, select Daybreak explicitly with `Access_Programs.Cyber`. Use `daybreak_red` for an approved GPT-6 Cyber or GPT-5.6 Cyber project. Daybreak Blue uses compatible general-purpose models, such as GPT-6 Sol.

```csharp
var parameter = new ResponseCreateParameter
{
    Model = ModelNames.Gpt_5_6_Cyber,
    Access_Programs = new() { Cyber = "daybreak_red" },
    Safety_Identifier = "stable-pseudonymous-user-id",
};
parameter.AddUserMessage("Suggest a regression test for a path traversal fix.");
var response = await openAIClient.ResponseCreateAsync(parameter);
```

Azure uses the approved deployment and provider-specific access instructions. The Blue and Red request values above follow the direct OpenAI API contract. Enrollment, Azure subscription approval, deployment creation and approval renewal are administered by the provider and your Azure administrator. Confirm model availability and any approval expiry for your subscription before use. The text cost estimator returns `null` for these specialized model constants; use provider-specific rates for billing estimates.

See [Azure OpenAI v1](https://learn.microsoft.com/en-us/azure/foundry/openai/api-version-lifecycle), [Trusted Access for Cyber](https://openai.com/ja-JP/index/trusted-access-for-cyber/), [OpenAI Daybreak API](https://developers.openai.com/api/docs/guides/daybreak) and [OpenAI model pricing](https://developers.openai.com/api/docs/pricing).

## GPT-6.2

Use `ModelNames.Gpt_6_2_Astra` or `ModelNames.Gpt_6_2_Sol` with Responses or Chat Completions. Tool calling uses Responses. Supported reasoning levels start at `low`; choose `low` when migrating a request that used `none` or `minimal`. Omit sampling and log-probability parameters as described in the migration guide.

For reusable instructions, add a developer message at the start of `Input` to make it eligible for prompt caching. Keep prior input items in order across turns to preserve reasoning context.

`CalculateCost` includes standard text-token rates for both models, 30-minute and 12-hour cache writes, and long-context adjustments above 272,000 input tokens.

See the [GPT-6.2 migration guide](https://developers.openai.com/api/docs/guides/latest-model), [Astra model details](https://developers.openai.com/api/docs/models/gpt-6.2-astra) and [Sol model details](https://developers.openai.com/api/docs/models/gpt-6.2-sol).

## Current Responses API options

```csharp
var parameter = new ResponseCreateParameter
{
    Model = ModelNames.Gpt_6_2_Sol,
    Reasoning = new Reasoning { Effort = "medium", Context = "all_turns" },
    Prompt_Cache_Options = new PromptCacheOptions { Mode = "implicit", Ttl = "30m" },
};
parameter.AddUserMessage("Review this migration plan.");
var response = await client.ResponseCreateAsync(parameter);

var next = new ResponseCreateParameter
{
    Model = parameter.Model,
    Previous_Response_Id = response.Id,
    Reasoning = parameter.Reasoning,
};
next.AddConfigurationUpdate("high");
next.AddUserMessage("Analyze the failure modes.");
var followUp = await client.ResponseCreateAsync(next);
```

Set `Reasoning.Mode = "pro"` for supported models. Configuration updates apply only to standard, single-agent GPT-6 requests; do not combine them with pro mode, automatic compaction/truncation, or adjacent updates. Add the update before the next user message.

For explicit caching, use `Prompt_Cache_Options.Mode = "explicit"` and assign a `PromptCacheBreakpoint` to the last reusable content's `Prompt_Cache_Breakpoint`. `Prewarm = true` prepares the cache without output. Older models can use `Prompt_Cache_Retention` instead. Unset optional fields are omitted.

New constants include GPT-6.1 Sol, GPT-6 Sol/Luna, GPT Image 2.5 Sunburst/Flare, GPT-Realtime 2.1/Mini, GPT-Audio 1.5, and GPT-Live 1. For Live session creation, see the GPT-Live-1.1 section above. The Agents API requires a dedicated client. Image 2.5 works with the existing image endpoints; their `Quality` string accepts `xhigh` or `max`.

`CalculateCost(model, usage)` estimates standard text-token costs in USD. Named GPT-6 models use long-context rates above 272,000 input tokens. Responses estimates include GPT-5.6/GPT-6 cache writes; Chat Completions estimates now discount cached input. GPT-5.6 Sol uses the current standard rate checked on 2026-11-07. Other existing model prices were not fully refreshed. Service tiers, regional surcharges, tools and audio/image/session charges need separate accounting. New image and Live constants return `null` from this text-token estimator. The explicit-price Responses overload accepts a fifth `cacheWritePrice` argument; the original overload retains its historical cache-write rate.

Official references checked 2026-09-30:

- [API changelog](https://developers.openai.com/api/docs/changelog)
- [Model guidance](https://developers.openai.com/api/docs/guides/latest-model)
- [Reasoning](https://developers.openai.com/api/docs/guides/reasoning)
- [Prompt caching](https://developers.openai.com/api/docs/guides/prompt-caching)
- [Pricing](https://developers.openai.com/api/docs/pricing)

Run regression tests from the repository root with `dotnet test Net9/HigLabo.OpenAI.Test/HigLabo.OpenAI.Test.csproj`. Tests use a local HTTP handler and do not call the paid API.



## GPT-6.3 Astra

Use `ModelNames.Gpt_6_3_Astra` with the existing Responses APIs. Standard text-token estimates include cache reads, 30-minute / 12-hour cache writes, and long-context rates above 272,000 input tokens. See the [model and pricing](https://developers.openai.com/api/docs/models/gpt-6.3-astra).

For fixed effort, use `low`, `medium`, `high`, `xhigh`, or `max`. When migrating from GPT-6.2 Astra, omit `Reasoning.Mode = "pro"` and use `Service_Tier = "fast"` or omit the tier instead of `"ultrafast"`. See the [migration guide](https://developers.openai.com/api/docs/guides/latest-model).

For [persistent reasoning](https://developers.openai.com/api/docs/guides/persistent-reasoning) (beta), omit `Effort`, include the hosted clock tool, and use the supported `24h` deadline. The caller controls retrieval and cancellation using the existing Responses APIs; this example only starts the response.

```csharp
var request = new ResponseCreateParameter
{
    Model = ModelNames.Gpt_6_3_Astra,
    Background = true,
    Reasoning = new() { Experimental = new() { Persistent = new() { Deadline = "24h" } } },
    Tools = new() { new ClockTool() },
};
request.AddUserMessage("Plan an 11-week season for 12 teams, with each team playing once a week.");
var response = await client.ResponseCreateAsync(request);
```

For [audio understanding](https://developers.openai.com/api/docs/guides/audio-understanding), use `request.AddAudio(fileId)` after uploading audio with Files API purpose `user_data`, or `request.AddAudio("audio/mpeg", audioBytes)` for an inline data URL. For raw PCM, set `ResponseInputContent.Format` to `new { type = "audio/pcm", sample_rate = 16000 }` alongside `Audio_Url`.

For [hosted video understanding](https://developers.openai.com/api/docs/guides/tools-video-understanding), upload a video with purpose `user_data`, then call `request.AddVideo(fileId)` and include `new VideoReadTool()` in `Tools`. The server executes `video_read`; client-executed video tools require their own tool-result handling. Audio/video and tool charges are outside the standard text-token estimate.
