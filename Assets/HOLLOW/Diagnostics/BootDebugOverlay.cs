using System;
using UnityEngine;

namespace HollowLiving.Diagnostics
{
    [DefaultExecutionOrder(-32000)]
    public sealed class BootDebugOverlay : MonoBehaviour
    {
        private const int MaxExceptionLength = 2400;
        private static BootDebugOverlay instance;
        private static string currentStage = "Waiting for Unity runtime";
        private static string latestException = "";
        private TextMesh label;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (instance != null) return;
            currentStage = "Starting Unity runtime";
            latestException = "";
            try
            {
                var root = new GameObject("Boot Debug Overlay");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<BootDebugOverlay>();
                MarkStage("Runtime initialized; waiting for scene");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public static void MarkStage(string stage)
        {
            currentStage = stage;
            Debug.Log("[Boot] " + stage);
        }

        private void Awake()
        {
            instance = this;
            Application.logMessageReceived += OnLogMessageReceived;
        }

        private void Update()
        {
            if (label == null)
            {
                var camera = Camera.main;
                if (camera == null) return;

                var textObject = new GameObject("Boot Debug Text");
                textObject.transform.SetParent(camera.transform, false);
                textObject.transform.localPosition = new Vector3(-.62f, .38f, 1.1f);
                label = textObject.AddComponent<TextMesh>();
                label.anchor = TextAnchor.UpperLeft;
                label.alignment = TextAlignment.Left;
                label.fontSize = 32;
                label.characterSize = .004f;
                label.color = Color.white;
            }

            label.text = latestException.Length == 0
                ? "BOOT DEBUG\nStage: " + currentStage
                : "BOOT DEBUG\nStage: " + currentStage + "\n\nLast error:\n" + latestException;
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            string message = type + ": " + condition + (string.IsNullOrEmpty(stackTrace) ? "" : "\n" + stackTrace);
            latestException = message.Length <= MaxExceptionLength
                ? message
                : message.Substring(0, MaxExceptionLength) + "\n[truncated]";
        }

        private void OnGUI()
        {
            if (label != null) return;
            string message = latestException.Length == 0
                ? "BOOT DEBUG\nStage: " + currentStage
                : "BOOT DEBUG\nStage: " + currentStage + "\n\nLast error:\n" + latestException;
            var panel = new Rect(12, 12, Mathf.Clamp(Screen.width - 24, 1, 720), latestException.Length == 0 ? 86 : 360);
            Color previous = GUI.color;
            GUI.color = new Color(0, 0, 0, .8f);
            GUI.Box(panel, GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 12, panel.y + 8, panel.width - 24, panel.height - 16), message);
            GUI.color = previous;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            if (instance == this) instance = null;
        }
    }
}
