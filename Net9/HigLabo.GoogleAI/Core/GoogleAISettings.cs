using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HigLabo.GoogleAI;

public class GoogleAISettings
{
    public string ApiKey { get; set; } = "";
    /// <summary>REST path version for Interactions requests. Use v1 for stable features.</summary>
    public string InteractionsApiVersion { get; set; } = "v1beta";

    public GoogleAISettings() { }
    public GoogleAISettings(string apiKey)
    {
        this.ApiKey = apiKey;
    }
}
