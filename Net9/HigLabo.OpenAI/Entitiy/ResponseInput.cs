using HigLabo.Core;

namespace HigLabo.OpenAI;
public enum ResponseInputRole
{
    User,
    Assistant,
    System,
    Developer,
}
public class ResponseInput : List<ResponseInputMessage>
{
    /// <summary>Preserves every item of a compacted context window, including encrypted items.</summary>
    public static ResponseInput FromItems(IEnumerable<global::Newtonsoft.Json.Linq.JToken> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var input = new ResponseInput();
        foreach (var item in items)
        {
            if (item is not global::Newtonsoft.Json.Linq.JObject value)
                throw new ArgumentException("Response input items must be JSON objects.", nameof(items));
            input.Add(new ResponseRawInputMessage(value));
        }
        return input;
    }
    public void AddConfigurationUpdate(string reasoningEffort)
    {
        this.Add(new ResponseConfigurationUpdateMessage(reasoningEffort));
    }
    public void AddUserMessage(string text)
    {
        this.AddMessage(ResponseInputRole.User, text);
    }
    public void AddMessage(ResponseInputRole role, string text)
    {
        var input = new ResponseInputMessage();
        input.Role = role.ToStringFromEnum().ToLower();
        var content = new ResponseInputContent();
        content.Type = "input_text";
        content.Text = text;
        input.Content.Add(content);
        this.Add(input);
    }
    public void AddFile(string fileName, string contentType, Stream stream)
    {
        var input = new ResponseInputMessage();
        input.Role = "user";
        input.AddFile(fileName, contentType, stream);
        this.Add(input);
    }
    public void AddImage(string contentType, byte[] data)
    {
        var input = new ResponseInputMessage();
        input.Role = "user";
        input.AddImage(contentType, data);
        this.Add(input);
    }
    public void AddAudio(string fileId)
    {
        var input = new ResponseInputMessage { Role = "user" };
        input.AddAudio(fileId);
        this.Add(input);
    }
    public void AddAudio(string contentType, byte[] data)
    {
        var input = new ResponseInputMessage { Role = "user" };
        input.AddAudio(contentType, data);
        this.Add(input);
    }
    public void AddVideo(string fileId)
    {
        var input = new ResponseInputMessage { Role = "user" };
        input.AddVideo(fileId);
        this.Add(input);
    }
    public void AddToolCallMessage(ResponseStreamOutputItem.OutputItem toolCall, string output)
    {
        {
            var input = new ResponseToolOutputMessage();
            input.Type = "function_call";
            input.Call_Id = toolCall.Call_Id;
            input.Name = toolCall.Name;
            input.Arguments = toolCall.Arguments;
            this.Add(input);
        }
        {
            var input = new ResponseToolOutputMessage();
            input.Type = "function_call_output";
            input.Call_Id = toolCall.Call_Id;
            input.Output = output;
            this.Add(input);
        }
    }
}
public partial class ResponseCreateParameter
{
    /// <summary>Add before the next user message. Supported in GPT-6 standard, single-agent mode.</summary>
    public void AddConfigurationUpdate(string reasoningEffort)
    {
        this.Input ??= new();
        this.Input.AddConfigurationUpdate(reasoningEffort);
    }
    public void AddUserMessage(string text)
    {
        if (this.Input == null) { this.Input = new(); }
        this.Input.AddMessage(ResponseInputRole.User, text);
    }
    public void AddMessage(ResponseInputRole role, string text)
    {
        if (this.Input == null) { this.Input = new(); }
        this.Input.AddMessage(role, text);
    }
    public void AddFile(string fileName, string contentType, Stream stream)
    {
        if (this.Input == null) { this.Input = new(); }
        this.Input.AddFile(fileName, contentType, stream);
    }
    public void AddImage(string contentType, byte[] data)
    {
        if (this.Input == null) { this.Input = new(); }
        this.Input.AddImage(contentType, data);
    }
    public void AddAudio(string fileId)
    {
        this.Input ??= new();
        this.Input.AddAudio(fileId);
    }
    public void AddAudio(string contentType, byte[] data)
    {
        this.Input ??= new();
        this.Input.AddAudio(contentType, data);
    }
    /// <summary>Add an uploaded video. Include VideoReadTool in Tools.</summary>
    public void AddVideo(string fileId)
    {
        this.Input ??= new();
        this.Input.AddVideo(fileId);
    }
    public void AddToolCallMessage(ResponseStreamOutputItem.OutputItem toolCall, string output)
    {
        if (this.Input == null) { this.Input = new(); }
        this.Input.AddToolCallMessage(toolCall, output);
    }
}
public class ResponseInputMessage 
{
    public List<ResponseInputContent> Content { get; internal set; } = new();
    public string Role { get; set; } = "";
    public string? Type { get; set; }

    public void AddImage(string imageUrl)
    {
        var content = new ResponseInputContent();
        content.Type = "input_image";
        content.Image_Url = imageUrl;
        this.Content.Add(content);
    }
    public void AddFile(string fileId)
    {
        var content = new ResponseInputContent();
        content.Type = "input_file";
        content.File_Id = fileId;
        this.Content.Add(content);
    }

    /// <summary>Add audio uploaded with Files API purpose user_data.</summary>
    public void AddAudio(string fileId)
    {
        this.Content.Add(new ResponseInputContent { Type = "input_audio", File_Id = fileId });
    }
    public void AddAudio(string contentType, byte[] data)
    {
        this.Content.Add(new ResponseInputContent
        {
            Type = "input_audio",
            Audio_Url = data.CreateBase64FileString(contentType),
        });
    }
    /// <summary>Add a video uploaded with Files API purpose user_data. Include VideoReadTool in Tools.</summary>
    public void AddVideo(string fileId)
    {
        this.Content.Add(new ResponseInputContent
        {
            Type = "input_video_reference", Execution = "server", File_Id = fileId,
        });
    }

    public void AddPngImage(byte[] data)
    {
        this.AddImage("image/png", data);
    }
    public void AddJpegImage(byte[] data)
    {
        this.AddImage("image/jpeg", data);
    }
    public void AddImage(string contentType, byte[] data)
    {
        var content = new ResponseInputContent();
        content.Type = "input_image";
        content.FileName = null;
        content.Image_Url = data.CreateBase64FileString(contentType);
        this.Content.Add(content);
    }

    public void AddFile(string fileName, string contentType, Stream stream)
    {
        this.AddFile(fileName, contentType, stream.ToByteArray());
    }
    public void AddFile(string fileName, string contentType, byte[] data)
    {
        this.AddFile(fileName, data.CreateBase64FileString(contentType));
    }
    public void AddFile(string fileName, string base64EncodedData)
    {
        var content = new ResponseInputContent();
        content.Type = "input_file";
        content.FileName = fileName;
        content.File_Data = base64EncodedData;
        this.Content.Add(content);
    }
}
public class ResponseToolOutputMessage : ResponseInputMessage
{
    public new string? Role { get; private set; } 
    public new object? Content { get; private set; }
    public string? Call_Id { get; set; }
    public string? Name { get; set; }
    public string? Arguments { get; set; }
    public string? Output { get; set; }
}
public class ResponseInputContent
{
    public PromptCacheBreakpoint? Prompt_Cache_Breakpoint { get; set; }
    public string Type { get; set; } = "";
    public string? Text { get; set; }
    public string? File_Id { get; set; }
    public string? FileName { get; set; }
    public string? File_Data { get; set; }
    public string? Image_Url { get; set; }
    /// <summary>Inline audio data URL, for example data:audio/mpeg;base64,...</summary>
    public string? Audio_Url { get; set; }
    /// <summary>Audio format configuration, required for raw PCM (type and sample_rate).</summary>
    public object? Format { get; set; }
    public string? Execution { get; set; }
    public string? Detail { get; set; }
}
public class ResponseConfigurationUpdateMessage : ResponseInputMessage
{
    public new string? Role { get; private set; }
    public new object? Content { get; private set; }
    public ConfigurationReasoning Reasoning { get; set; }

    public ResponseConfigurationUpdateMessage(string reasoningEffort)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reasoningEffort);
        this.Type = "configuration_update";
        this.Reasoning = new ConfigurationReasoning { Effort = reasoningEffort };
    }

    public class ConfigurationReasoning
    {
        public string Effort { get; set; } = "";
    }
}
