using System;

namespace HollowLiving.AI.Providers
{
    [Serializable] public sealed class DialogueLine { public string role, text; }
    [Serializable] public sealed class ConversationRequest
    {
        public string model, language, personality, apartment, text;
        public string[] memories;
        public DialogueLine[] history;
    }
    [Serializable] public sealed class ProviderProfile
    {
        public string id, label, endpoint, model, transcriptionModel;
        public bool supportsVoice;
    }
    [Serializable] public sealed class ProviderPreferences
    {
        public string activeId = "local";
        public bool allowRemote;
        public ProviderProfile[] profiles = Array.Empty<ProviderProfile>();
    }
    public interface IAIProvider
    {
        bool SupportsVoice { get; }
        System.Collections.IEnumerator Reply(ConversationRequest request, Action<string,string> complete);
        System.Collections.IEnumerator Transcribe(byte[] wav, string language, Action<string,string> complete);
    }
}
