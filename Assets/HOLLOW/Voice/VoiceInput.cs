using System.Collections;
using System.IO;
using HollowLiving.AI;
using HollowLiving.AI.Providers;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace HollowLiving.Voice
{
    public sealed class VoiceInput : MonoBehaviour
    {
        private AIProviderManager providers;
        private ConversationController conversation;
        private InputAction talk;
        private AudioClip recording;
        private float started;
        private bool sending;
        public bool Consent { get; private set; }
        public string State { get; private set; } = "Voice off";
        private void Awake()
        {
            providers = GetComponent<AIProviderManager>(); conversation = GetComponent<ConversationController>();
            talk = new InputAction("Push to talk", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
            talk.AddBinding("<Keyboard>/v");
        }
        private void OnEnable() { talk?.Enable(); }
        private void OnDisable() { talk?.Disable(); Cancel(); StopAllCoroutines(); sending = false; }
        private void OnDestroy() { talk?.Dispose(); }
        public void SetConsent(bool value) { Consent = value; if (!value) Cancel(); State = value ? "Voice enabled" : "Voice off"; }
        private void Update()
        {
            if (!Consent || sending) return;
            if (talk.WasPressedThisFrame() && recording == null)
            {
                if (!providers.Current().SupportsVoice) { State = "Select a voice capable provider"; return; }
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
                { Permission.RequestUserPermission(Permission.Microphone); State = "Grant microphone permission and press again"; return; }
#endif
                if (Microphone.devices.Length == 0) { State = "Microphone unavailable"; return; }
                recording = Microphone.Start(null, false, 10, 16000); started = Time.unscaledTime;
                State = recording != null ? "Listening" : "Microphone unavailable";
            }
            if (recording != null && (talk.WasReleasedThisFrame() || Time.unscaledTime - started >= 9.5f)) Finish();
        }
        private void Cancel()
        {
            if (recording != null) { Microphone.End(null); Destroy(recording); recording = null; }
        }
        private void Finish()
        {
            int frames = Microphone.GetPosition(null);
            if (frames <= 0 && Time.unscaledTime - started >= 9) frames = recording.samples;
            var clip = recording; recording = null; Microphone.End(null);
            byte[] wav = frames > 0 ? Encode(clip, Mathf.Min(frames, clip.samples)) : null;
            Destroy(clip);
            if (wav == null) { State = "No audio captured"; return; }
            StartCoroutine(Transcribe(wav));
        }
        private IEnumerator Transcribe(byte[] wav)
        {
            sending = true; State = "Transcribing"; string text = null, error = null;
            yield return providers.Current().Transcribe(wav, GetComponent<HollowLiving.Simulation.CompanionDirector>().Appearance?.language ?? "ar", (r,e) => { text=r; error=e; });
            sending = false; State = error ?? "Voice enabled";
            if (error == null && !string.IsNullOrWhiteSpace(text)) conversation.Submit(text);
        }
        private static byte[] Encode(AudioClip clip, int frames)
        {
            int channels = clip.channels; var samples = new float[frames * channels]; clip.GetData(samples, 0);
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                int bytes = samples.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + bytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1);
                writer.Write((short)channels); writer.Write(clip.frequency); writer.Write(clip.frequency * channels * 2);
                writer.Write((short)(channels * 2)); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(bytes);
                foreach (float sample in samples) writer.Write((short)(Mathf.Clamp(sample,-1,1)*32767));
                return stream.ToArray();
            }
        }
    }
}

