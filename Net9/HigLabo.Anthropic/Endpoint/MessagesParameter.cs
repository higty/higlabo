using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HigLabo.Anthropic;

public partial class MessagesParameter : RestApiParameter, IRestApiParameter
{
    string IRestApiParameter.HttpMethod { get; } = "POST";
    public string Model { get; set; } = "";
    public List<IChatMessage> Messages { get; set; } = new();
    public string System { get; set; } = "";
    public int Max_Tokens { get; set; } = 1024;
    public object? MetaData { get; set; }
    public List<string>? Stop_Sequences { get; set; }
    public bool? Stream { get; set; }
    public List<AnthropicTool>? Tools { get; set; }
    public object? Tool_Choice { get; set; }
    public object? Thinking { get; set; }
    public object? Output_Config { get; set; }
    public object? Cache_Control { get; set; }
    public string? Speed { get; set; }
    public MessageThread? Thread { get; set; }

    string IRestApiParameter.GetApiPath()
    {
        return $"/messages";
    }
    public override object GetRequestBody()
    {
        var body = new Dictionary<string, object?>
        {
            ["model"] = this.Model,
            ["messages"] = this.Messages,
            ["max_tokens"] = this.Max_Tokens,
        };

        if (this.Thread?.Type != "continue")
        {
            body["system"] = this.System;
            if (this.Tools != null) { body["tools"] = this.Tools; }
        }
        if (this.MetaData != null) { body["metadata"] = this.MetaData; }
        if (this.Stop_Sequences != null) { body["stop_sequences"] = this.Stop_Sequences; }
        if (this.Stream != null) { body["stream"] = this.Stream; }
        if (this.Tool_Choice != null) { body["tool_choice"] = this.Tool_Choice; }
        if (this.Thinking != null) { body["thinking"] = this.Thinking; }
        if (this.Output_Config != null) { body["output_config"] = this.Output_Config; }
        if (this.Cache_Control != null) { body["cache_control"] = this.Cache_Control; }
        if (this.Speed != null) { body["speed"] = this.Speed; }
        if (this.Thread != null)
        {
            var thread = new Dictionary<string, string> { ["type"] = this.Thread.Type };
            if (this.Thread.Previous_Message_Id != null)
            {
                thread["previous_message_id"] = this.Thread.Previous_Message_Id;
            }
            body["thread"] = thread;
        }
        return body;
    }

    public void AddMessage(ChatMessageRole role, string content)
    {
        this.Messages.Add(new ChatMessage(role, content));
    }
    public void AddUserMessage(string content)
    {
        this.Messages.Add(new ChatMessage(ChatMessageRole.User, content));
    }
    public void AddAssistantMessage(string content)
    {
        this.Messages.Add(new ChatMessage(ChatMessageRole.Assistant, content));
    }
    public void SetTools(AnthropicTools tools)
    {
        this.Tools = tools.ToList();
    }
    public void SetMaxTokens()
    {
        switch (this.Model)
        {
            case ModelNames.ClaudeFable5_2:
            case ModelNames.ClaudeMythos5_2:
            case ModelNames.ClaudeFable5_1:
            case ModelNames.ClaudeMythos5_1:
            case ModelNames.ClaudeOpus5_5:
            case ModelNames.ClaudeSonnet5_5:
            case ModelNames.ClaudeHaiku5_5:
                this.Max_Tokens = 128_000;
                break;
            case ModelNames.ClaudeOpus4_1:
            case ModelNames.ClaudeOpus4:
                this.Max_Tokens = 32000;
                break;
            case ModelNames.ClaudeSonnet4:
            case ModelNames.Claude3_7Sonnet:
                this.Max_Tokens = 64000;
                break;
            case ModelNames.Claude3_5Haiku:
                this.Max_Tokens = 8192;
                break;
            case ModelNames.Claude3Haiku:
                this.Max_Tokens = 4096;
                break;
        }
    }

}

public sealed record MessageThread(string Type, string? Previous_Message_Id = null);
