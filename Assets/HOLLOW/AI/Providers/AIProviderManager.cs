using System;
using System.Collections;
using HollowLiving.Diagnostics;
using HollowLiving.SaveSystem;
using UnityEngine;

namespace HollowLiving.AI.Providers
{
    public sealed class AIProviderManager : MonoBehaviour
    {
        public ProviderPreferences Preferences { get; private set; }
        private void Awake() { Preferences = new ProviderPreferences(); }

        private IEnumerator Start()
        {
            yield return null;
            BootDebugOverlay.MarkStage("Loading local AI preferences");
            try
            {
                Preferences = LocalJsonStore.Read("providers.json", () => new ProviderPreferences());
                var defaults = Resources.Load<TextAsset>("HollowProviders");
                if (defaults != null)
                {
                    var config = JsonUtility.FromJson<ProviderPreferences>(defaults.text);
                    if (config?.profiles != null)
                        foreach (var profile in config.profiles)
                            if (profile != null && Find(profile.id) == null) Configure(profile);
                }
            }
            catch (Exception e)
            {
                Preferences = new ProviderPreferences();
                Debug.LogException(e, this);
            }
        }
        public void Save() => LocalJsonStore.Write("providers.json", Preferences);
        public void SetRemoteConsent(bool allowed) { Preferences.allowRemote = allowed; Save(); }
        public bool Select(string id)
        {
            if (id != "local" && Find(id) == null) return false;
            Preferences.activeId = id; Save(); return true;
        }
        public void Configure(ProviderProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.id) || profile.id == "local") throw new ArgumentException("Invalid provider ID.");
            if (!Uri.TryCreate(profile.endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) throw new ArgumentException("HTTPS endpoint required.");
            var list = new System.Collections.Generic.List<ProviderProfile>(Preferences.profiles ?? Array.Empty<ProviderProfile>());
            int index = list.FindIndex(p => p != null && p.id == profile.id);
            if (index < 0) list.Add(profile); else list[index] = profile;
            Preferences.profiles = list.ToArray(); Save();
        }
        private ProviderProfile Find(string id) => Array.Find(Preferences.profiles ?? Array.Empty<ProviderProfile>(), p => p != null && p.id == id);
        public string ActiveLabel => Preferences.activeId ?? "local";
        public void Next()
        {
            var ids = new System.Collections.Generic.List<string> { "local" };
            foreach (var p in Preferences.profiles ?? Array.Empty<ProviderProfile>()) if (p != null) ids.Add(p.id);
            Select(ids[(ids.IndexOf(ActiveLabel)+1)%ids.Count]);
        }
        public string ConnectionStatus { get; private set; } = "Untested";
        public void TestConnection()
        {
            ConnectionStatus = "Testing";
            StartCoroutine(TestRoutine());
        }
        private System.Collections.IEnumerator TestRoutine()
        {
            string reply = null, error = null;
            yield return Current().Reply(new ConversationRequest {
                text = "Connection test. Reply OK.", language = "en-US", personality = "neutral",
                apartment = "", memories = Array.Empty<string>(), history = Array.Empty<DialogueLine>()
            }, (r,e) => { reply = r; error = e; });
            ConnectionStatus = error == null && !string.IsNullOrWhiteSpace(reply) ? "Connected" : error ?? "Failed";
        }
        public IAIProvider Current()
        {
            var profile = Find(Preferences.activeId);
            return Preferences.allowRemote && profile != null ? (IAIProvider)new HttpDialogueProvider(profile) : new LocalDialogueProvider();
        }
    }
}

