using System.Runtime.Serialization;

namespace HigLabo.GoogleAI;

public enum FinishReason
{
    [EnumMember(Value = "FINISH_REASON_UNSPECIFIED")]
    Unspecified,
    Stop,
    Max_Tokens,
    Safety,
    Recitation,
    Other,
    IMAGE_SAFETY,
    Blocklist,
    Prohibited_Content,
    SPII,
    Malformed_Function_Call,
    Image_Prohibited_Content,
    Image_Other,
    No_Image,
    Image_Recitation,
    Unexpected_Tool_Call,
    Too_Many_Tool_Calls,
    Missing_Thought_Signature,
    Malformed_Response,
    Escalation,
    Pup_Limited_Disabled,
    Continuation,
    Language,
}
