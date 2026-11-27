using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HigLabo.OpenAI;

public class AzureSettings
{
    public string ApiKey { get; set; } = "";
    /// <summary>
    /// Azure resource endpoint. With UseV1Api, a full /openai/v1 base URL is also accepted.
    /// </summary>
    public string EndpointUrl { get; set; } = "";
    public string DeploymentId { get; set; } = "";
    public string ApiVersion { get; set; } = "2024-10-01-preview";
    /// <summary>Use /openai/v1 and pass the deployment name in the request's Model property.</summary>
    public bool UseV1Api { get; set; }
    public bool DeploymentInQueryString { get; set; } = false;

    public AzureSettings()
    {
    }
    public AzureSettings(string apiKey, string endpointUri, string deploymentId)
    {
        this.ApiKey = apiKey;
        this.EndpointUrl = endpointUri;
        this.DeploymentId = deploymentId;
    }
}
