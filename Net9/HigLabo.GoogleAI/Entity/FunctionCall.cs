using HigLabo.Newtonsoft;
using Newtonsoft.Json;

namespace HigLabo.GoogleAI;

public class FunctionCall
{
    public string Name { get; set; } = "";
    public string? Id { get; set; }
    [JsonConverter(typeof(PreserveCaseJsonConverter))]
    public object Args { get; set; } = new();

    public override string ToString()
    {
        return $"{this.Name}({this.Args})";
    }
}
