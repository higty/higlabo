namespace HigLabo.GoogleAI;

public class Candidate
{
    public Content Content { get; set; } = new();
    public FinishReason FinishReason { get; set; }
    public string? FinishMessage { get; set; }
    public int Index { get; set; }
    public string? ContinuationToken { get; set; }
    public List<SafetyRating> SafetyRatings { get; set; } = new();
    public GroundingMetaData? GroundingMetaData { get; set; }
    public CitationMetadata? CitationMetadata { get; set; }
}
