using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;

namespace HollowLiving.AI.Providers
{
    public sealed class LocalDialogueProvider : IAIProvider
    {
        public bool SupportsVoice => false;
        public IEnumerator Reply(ConversationRequest request, Action<string,string> complete)
        {
            string text = (request.text ?? "").Trim().ToLowerInvariant();
            var intent=CompanionIntent.Parse(text);
            string answer;
            if (!string.IsNullOrEmpty(intent.Activity)) answer = "حاضر، بحاول أسوي اللي طلبته.";
            else if (intent.Reaction==ReactionKind.Greet) answer = "أهلًا، كيف تحب أن نرتب الشقة اليوم؟";
            else if (intent.Reaction==ReactionKind.Thanks) answer = "العفو!";
            else if (intent.Reaction==ReactionKind.Concern) answer = "آسف إنك تمر بهذا الشعور. تحب تتكلم عنه؟";
            else if (text.Contains("اسم") || text.Contains("name")) answer = "يمكنك تغيير اسمي من إعدادات الشخصية.";
            else if (text.Contains("شقة") || text.Contains("home")) answer = "يمكنك تعديل الجدران والأثاث من أوضاع التحرير.";
            else answer = "سمعتك. يمكنك تفعيل مزود المحادثة الخارجي للحصول على حوار أوسع.";
            complete(answer, null); yield break;
        }
        public IEnumerator Transcribe(byte[] wav, string language, Action<string,string> complete)
        { complete(null, "Local dialogue does not transcribe audio."); yield break; }
    }

    public sealed class HttpDialogueProvider : IAIProvider
    {
        private readonly ProviderProfile profile;
        public HttpDialogueProvider(ProviderProfile profile) { this.profile = profile; }
        public bool SupportsVoice => profile.supportsVoice;
        [Serializable] private sealed class Response { public string text; }
        [Serializable] private sealed class AudioRequest { public string audioBase64, language, model; }
        public IEnumerator Reply(ConversationRequest request, Action<string,string> complete)
        {
            request.model = profile.model;
            yield return Post("/reply", JsonUtility.ToJson(request), complete);
        }
        public IEnumerator Transcribe(byte[] wav, string language, Action<string,string> complete)
        {
            if (!SupportsVoice) { complete(null, "Voice is unavailable for this provider."); yield break; }
            var payload = new AudioRequest { audioBase64 = Convert.ToBase64String(wav), language = language, model = profile.transcriptionModel };
            yield return Post("/transcribe", JsonUtility.ToJson(payload), complete);
        }
        private IEnumerator Post(string route, string json, Action<string,string> complete)
        {
            if (!Uri.TryCreate(profile.endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            { complete(null, "A valid HTTPS backend endpoint is required."); yield break; }
            using (var request = new UnityWebRequest(profile.endpoint.TrimEnd('/') + route, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json"); request.timeout = 45;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) { complete(null, "Backend request failed."); yield break; }
                Response response = null;
                bool invalidResponse = false;
                try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    invalidResponse = true;
                }
                if (invalidResponse)
                {
                    complete(null, "Invalid backend response.");
                    yield break;
                }
                if (response == null || string.IsNullOrWhiteSpace(response.text)) { complete(null, "Invalid backend response."); yield break; }
                complete(response.text, null);
            }
        }
    }
}
