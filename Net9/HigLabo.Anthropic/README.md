How to use?
Download via Nuget search by HigLabo.Anthropic

All source code is 
https://github.com/higty/higlabo/tree/master/Net9

HigLabo.Anthropic is that.

You can see sample code at
https://github.com/higty/higlabo/blob/master/Net9/HigLabo.Anthropic.SampleConsoleApp/AnthropicClientPlayground.cs

Nuget: HigLabo.Anthropic

## API version 2026-10-21

Version 10.3.0.0 targets API version `2026-10-21` by default and supports .NET 8, 9, and 10.

```csharp
var client = new AnthropicClient(apiKey);
var parameter = new MessagesParameter { Model = ModelNames.ClaudeSonnet5_5, Max_Tokens = 4096 };
parameter.AddUserMessage("Hello, Claude");
var response = await client.MessagesAsync(parameter);
```

Migration from earlier HigLabo.Anthropic versions:

- Remove assignments to `MessagesParameter.Temperature`, `Top_P`, and `Top_K`. These properties and JSON fields are removed; the API rejects even their former defaults.
- For custom `IChatMessage` blocks, put documents in user messages. Direct assistant documents return HTTP 400; nested tool-result documents remain accepted.
- Remove non-empty text `citations` arrays from user messages, including search results. Assistant citations and document/search-result `citations: { enabled: true }` remain accepted. The server validates these restrictions.
- `AnthropicSettings.BetaVersion` now defaults to empty. Stable tools need no beta header. Set it explicitly for beta features.

`AnthropicSettings.Version` still accepts an explicit version. For non-default sampling, keep the previous library and API `2023-06-01`.

Authentication retains the accepted `x-api-key` header. Official SDK, Admin API, and Enterprise Analytics changes do not affect this library.

See the [official migration guide](https://platform.claude.com/docs/en/api/migration-2026-10-21).

## Current Claude models

`ModelNames` includes Claude Fable and Mythos 5.2 and 5.1, and Claude Opus, Sonnet, and Haiku 5.5. `SetMaxTokens()` sets their Messages API output limit to 128,000. For a specific request, set `Max_Tokens` to your output budget.

Use `Output_Config = new { effort = "low" }` to control adaptive thinking, or set `format` in the same object for structured output. Check the model's supported [thinking and tool choices](https://platform.claude.com/docs/en/api/errors) when migrating a request.

Set `Speed = "fast"` to opt in on supported models such as Claude Fable 5.2 or Opus 5.5. `ModelNames.CalculateCost` estimates token charges using the response usage, including the reported speed, prompt caching, and Haiku 5.5's 100,000-input-token threshold. See the [pricing documentation](https://platform.claude.com/docs/en/about-claude/pricing).

### Message threads (beta)

Set `AnthropicSettings.BetaVersion` to `message-threads-2026-08-12` and send the first turn with `Thread = new MessageThread("create")`. For the next turn, send only the new messages and set `Thread = new MessageThread("continue", previousResponse.Id)`. Keep fixed settings such as the model, thinking, and `Cache_Control` the same on each turn. The client omits `system` and `tools` when continuing.

For streaming, use the ID in `MessagesStreamResult.Message` after `IsComplete` is true. If the API returns `thread_not_found` in `AnthropicServerException.Error.Details.Error_Code`, you can start a new thread with the full conversation. See the [message threads guide](https://platform.claude.com/docs/en/build-with-claude/message-threads).

Run the HTTP contract tests (no API key or network requests required):

```powershell
dotnet test Net9/HigLabo.Anthropic.Test/HigLabo.Anthropic.Test.csproj
```
