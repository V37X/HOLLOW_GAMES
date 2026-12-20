using System.Collections;
using HollowLiving.AI.Memory;
using HollowLiving.AI.Providers;
using HollowLiving.Core;
using HollowLiving.Diagnostics;
using HollowLiving.Simulation;
using HollowLiving.Voice;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace HollowLiving.AI
{
    public sealed class ConversationController : MonoBehaviour
    {
        private AIProviderManager providers;
        private CompanionDirector companion;
        private ApartmentWorld world;
        private SpeechOutput speech;
        private MemoryVault memory;
        private readonly System.Collections.Generic.List<DialogueLine> history = new System.Collections.Generic.List<DialogueLine>();
        private bool busy, resetPending;
        public bool SpeakEnabled { get; set; } = true;
        public string LastReply { get; private set; } = "Ready";
        public MemoryVault Memory => memory;
        public AIProviderManager Providers => providers;
        private void Awake()
        {
            providers = GetComponent<AIProviderManager>(); companion = GetComponent<CompanionDirector>();
            world = GetComponent<ApartmentWorld>(); speech = GetComponent<SpeechOutput>(); memory = new MemoryVault();
        }
        private IEnumerator Start()
        {
            yield return null;
            BootDebugOverlay.MarkStage("Loading local conversation memory");
            try { memory.Load(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
        public void Submit(string text)
        {
            if (busy || string.IsNullOrWhiteSpace(text)) return;
            text = text.Trim();
            if (HandleCommand(text)) return;
            companion?.ReactToUser(text);
            StartCoroutine(Reply(text));
        }
        private bool HandleCommand(string text)
        {
            string lower = text.ToLowerInvariant();
            if (lower == "memory on" || text == "شغل الذاكرة") { memory.Enable(true); Respond("Memory enabled."); return true; }
            if (lower == "memory off" || text == "أوقف الذاكرة") { memory.Enable(false); Respond("Memory disabled."); return true; }
            if (lower == "memories" || text == "الذكريات")
            {
                var lines = new System.Collections.Generic.List<string>();
                for (int i=0;i<memory.Data.items.Count;i++) lines.Add((i+1) + ". " + memory.Data.items[i].text);
                Respond(lines.Count == 0 ? "No saved memories." : string.Join("\n", lines)); return true;
            }
            if (lower == "reset memory" || text == "امسح الذاكرة") { resetPending = true; Respond("Say confirm reset memory to erase all memories."); return true; }
            if (resetPending && (lower == "confirm reset memory" || text == "تأكيد مسح الذاكرة"))
            { resetPending = false; memory.Reset(); Respond("Memory cleared."); return true; }
            resetPending = false;
            if (lower.StartsWith("remember ") || text.StartsWith("تذكر "))
            {
                string value = text.Substring(text.IndexOf(' ')+1);
                Respond(memory.Remember(value) ? "Saved to memory." : "Enable memory first."); return true;
            }
            var parts = text.Split(new[] {' '}, 3);
            if (parts.Length >= 2 && (parts[0].ToLowerInvariant() == "forget" || parts[0] == "انس"))
            {
                var item = MemoryAt(parts[1]); Respond(item != null && memory.Delete(item.id) ? "Memory deleted." : "Memory not found."); return true;
            }
            if (parts.Length == 3 && (parts[0].ToLowerInvariant() == "edit" || parts[0] == "عدل"))
            {
                var item = MemoryAt(parts[1]); Respond(item != null && memory.Edit(item.id, parts[2]) ? "Memory updated." : "Memory not found."); return true;
            }
            if (lower.StartsWith("name ") || text.StartsWith("اسم الشخصية "))
            {
                string name = lower.StartsWith("name ") ? text.Substring(5) : text.Substring("اسم الشخصية ".Length);
                if (companion.Appearance != null && !string.IsNullOrWhiteSpace(name)) { companion.Appearance.name = name.Trim(); companion.SaveAppearance(); }
                Respond("Name updated."); return true;
            }
            if (lower.StartsWith("personality "))
            { if (companion.Appearance != null) { companion.Appearance.personality = text.Substring(12); companion.SaveAppearance(); } Respond("Personality updated."); return true; }
            if (lower.StartsWith("language "))
            { if (companion.Appearance != null) { companion.Appearance.language = text.Substring(9); companion.SaveAppearance(); } Respond("Language updated."); return true; }
            if (lower == "sit" || lower == "read" || lower == "explore" || lower == "window" || lower == "kitchen" || lower == "watch")
            { companion.ReactToUser(text,false); companion.RequestActivity(char.ToUpperInvariant(lower[0])+lower.Substring(1)); Respond("Okay."); return true; }
            return false;
        }
        private MemoryItem MemoryAt(string number)
        {
            return int.TryParse(number, out int n) && n > 0 && n <= memory.Data.items.Count ? memory.Data.items[n-1] : null;
        }
        private IEnumerator Reply(string text)
        {
            busy = true; string response = null, error = null;
            var request = new ConversationRequest {
                text = text, language = companion.Appearance?.language ?? "ar-SA", personality = companion.Appearance?.personality ?? "calm",
                apartment = world.Current == null ? "" : world.Current.displayName + ", furniture: " + world.Current.furniture.Count,
                memories = memory.Context(), history = history.ToArray()
            };
            yield return providers.Current().Reply(request, (r,e) => { response=r; error=e; });
            busy = false;
            if (error != null || string.IsNullOrWhiteSpace(response)) { Respond(error ?? "No response."); yield break; }
            history.Add(new DialogueLine { role="user", text=text }); history.Add(new DialogueLine { role="assistant", text=response });
            while (history.Count > 12) history.RemoveAt(0);
            Respond(response);
        }
        public void Respond(string text)
        {
            LastReply = text; companion?.SpeakFor(text,SpeakEnabled);
            if (SpeakEnabled) speech?.Speak(text, companion?.Appearance?.language ?? "ar-SA", companion?.Appearance?.voiceName ?? "", companion?.Appearance?.voiceVolume ?? 1f);
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        private string typed = "";
        private void OnGUI()
        {
            if (!enabled) return;
            GUILayout.BeginArea(new Rect(12,12,420,110), GUI.skin.box);
            GUILayout.Label("Hollow Living companion");
            typed = GUILayout.TextField(typed);
            if (GUILayout.Button("Send")) { Submit(typed); typed = ""; }
            GUILayout.EndArea();
        }
#endif
    }
}
