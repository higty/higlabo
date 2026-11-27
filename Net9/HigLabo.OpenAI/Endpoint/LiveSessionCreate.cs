namespace HigLabo.OpenAI;

/// <summary>Creates a Live WebRTC session from the peer's SDP offer.</summary>
public class LiveSessionCreateParameter : RestApiParameter, IRestApiParameter
{
    string IRestApiParameter.HttpMethod => "POST";
    string IRestApiParameter.GetApiPath() => "/live/sessions";

    public LiveSessionConfiguration Session { get; set; } = new();
    public LiveWebRtcTransport Transport { get; set; } = new();

    public override object GetRequestBody() => new
    {
        session = Session,
        transport = Transport,
    };
}

public class LiveSessionConfiguration
{
    public string Model { get; set; } = "";
    public string? Instructions { get; set; }
    /// <summary>Initial text messages with developer, user or assistant roles.</summary>
    public object? Input { get; set; }
    public LiveAudioConfiguration? Audio { get; set; }
    public LiveDelegationConfiguration? Delegation { get; set; }
    public object? Client { get; set; }
    public string? Safety_Identifier { get; set; }
    public bool? Store { get; set; }
    public object? Triggers { get; set; }
    public LiveWakePolicy? Wake_Policy { get; set; }
}

public class LiveAudioConfiguration
{
    public LiveAudioOutputConfiguration? Output { get; set; }
}

public class LiveAudioOutputConfiguration
{
    /// <summary>A built-in voice name or a custom voice object containing its ID.</summary>
    public object? Voice { get; set; }
}

public class LiveDelegationConfiguration
{
    public string Type { get; set; } = "client";
    public LiveResponsesDelegationConfiguration? Responses { get; set; }
    public object? Decisions { get; set; }
    public int? Acknowledgement_Delay_Ms { get; set; }
}

public class LiveResponsesDelegationConfiguration
{
    public string Model { get; set; } = "";
    public string? Instructions { get; set; }
    public int? Max_Output_Tokens { get; set; }
    public bool? Parallel_Tool_Calls { get; set; }
    public Reasoning? Reasoning { get; set; }
    public string? Service_Tier { get; set; }
    public object? Text { get; set; }
    public object? Tool_Choice { get; set; }
    public List<Tool>? Tools { get; set; }
}

public class LiveWakePolicy
{
    public string Type { get; set; } = "speech";
    public double? Vad_Threshold { get; set; }
}

public class LiveWebRtcTransport
{
    public string Type { get; set; } = "webrtc";
    /// <summary>The SDP offer in the request, or SDP answer in the response.</summary>
    public string Sdp { get; set; } = "";
}

public class LiveSessionReference
{
    public string Id { get; set; } = "";
}

public class LiveSessionCreateResponse : RestApiResponse
{
    public LiveSessionReference Session { get; set; } = new();
    public LiveWebRtcTransport Transport { get; set; } = new();
}

public partial class OpenAIClient
{
    public ValueTask<LiveSessionCreateResponse> LiveSessionCreateAsync(LiveSessionCreateParameter parameter)
        => LiveSessionCreateAsync(parameter, CancellationToken.None);

    public ValueTask<LiveSessionCreateResponse> LiveSessionCreateAsync(LiveSessionCreateParameter parameter, CancellationToken cancellationToken)
        => SendJsonAsync<LiveSessionCreateParameter, LiveSessionCreateResponse>(parameter, cancellationToken);
}
