using System;
using System.Collections;
using UnityEngine;

namespace HollowLiving.Voice
{
    public sealed class SpeechOutput : MonoBehaviour
    {
        public bool HasSpeechEngine { get; private set; }
        public bool IsSpeaking { get; private set; }
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject tts;
        private volatile int init = -2;
        private float nextPoll;
        private void Update()
        {
            HasSpeechEngine=tts!=null && init==0;
            if(!HasSpeechEngine) { IsSpeaking=false; return; }
            if(Time.unscaledTime<nextPoll) return;
            nextPoll=Time.unscaledTime+.1f;
            IsSpeaking=tts.Call<bool>("isSpeaking");
        }
        private sealed class Listener : AndroidJavaProxy
        {
            private readonly SpeechOutput owner;
            public Listener(SpeechOutput owner) : base("android.speech.tts.TextToSpeech$OnInitListener") { this.owner = owner; }
            public void onInit(int status) { owner.init = status; }
        }
        private IEnumerator Start()
        {
            yield return null;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new Listener(this));
            }
            catch (Exception e) { Debug.LogException(e, this); }
        }
        private void OnDestroy() { if (tts != null) { tts.Call<int>("stop"); tts.Call("shutdown"); tts.Dispose(); } }
#endif
        public string[] Voices(string language)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (tts == null || init != 0) return System.Array.Empty<string>();
            var names = new System.Collections.Generic.List<string>();
            using (var voices = tts.Call<AndroidJavaObject>("getVoices"))
            using (var iterator = voices.Call<AndroidJavaObject>("iterator"))
            {
                while (iterator.Call<bool>("hasNext"))
                {
                    using (var voice = iterator.Call<AndroidJavaObject>("next"))
                    using (var locale = voice.Call<AndroidJavaObject>("getLocale"))
                        if (locale.Call<string>("toLanguageTag").StartsWith(language.Split('-')[0], System.StringComparison.OrdinalIgnoreCase))
                            names.Add(voice.Call<string>("getName"));
                }
            }
            names.Sort(); return names.ToArray();
#else
            return System.Array.Empty<string>();
#endif
        }
        public void Speak(string text, string language, string voiceName = "", float volume = 1f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (tts == null || init != 0) return;
            using (var localeClass = new AndroidJavaClass("java.util.Locale"))
            using (var locale = localeClass.CallStatic<AndroidJavaObject>("forLanguageTag", language))
            using (var args = new AndroidJavaObject("java.util.HashMap"))
            {
                tts.Call<int>("setLanguage", locale);
                if (!string.IsNullOrEmpty(voiceName))
                {
                    using (var voices = tts.Call<AndroidJavaObject>("getVoices"))
                    using (var iterator = voices.Call<AndroidJavaObject>("iterator"))
                    {
                        while (iterator.Call<bool>("hasNext"))
                        {
                            using (var voice = iterator.Call<AndroidJavaObject>("next"))
                                if (voice.Call<string>("getName") == voiceName) { tts.Call<int>("setVoice", voice); break; }
                        }
                    }
                }
                using (var bundle = new AndroidJavaObject("android.os.Bundle"))
                {
                    bundle.Call("putFloat", "volume", Mathf.Clamp01(volume));
                    tts.Call<int>("speak", text, 0, bundle, System.Guid.NewGuid().ToString());
                }
            }
#endif
        }
    }
}
