namespace HigLabo.OpenAI;
public class Reasoning
{
    /// <summary>Beta persistent reasoning. Omit Effort and include ClockTool when enabled.</summary>
    public ReasoningExperimental? Experimental { get; set; }
    public string? Effort { get; set; }
    public string? Mode { get; set; }
    public string? Context { get; set; }
    public string? Summary { get; set; } 

    public override string ToString()
    {
        return $"{this.Effort} {this.Summary}";
    }
    public object GetRequestBody()
    {
        return new
        {
            experimental = this.Experimental,
            effort = this.Effort,
            mode = this.Mode,
            context = this.Context,
            summary = this.Summary,
        };
    }
}

public class ReasoningExperimental
{
    public PersistentReasoningOptions? Persistent { get; set; }
}
public class PersistentReasoningOptions
{
    /// <summary>The only supported deadline is 24h.</summary>
    public string Deadline { get; set; } = "24h";
}
