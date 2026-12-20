using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HollowLiving.VR
{
    public static class BootDiagnostics
    {
        public static string CurrentStep { get; private set; } = "Waiting for scene initialization";
        internal static event Action StepChanged;

        public static void SetStep(string step)
        {
            CurrentStep = string.IsNullOrWhiteSpace(step) ? "Unknown initialization step" : step;
            StepChanged?.Invoke();
        }
    }

    [DefaultExecutionOrder(-1000)]
    public sealed class BootDebugOverlay : MonoBehaviour
    {
        private const int MaxLines = 12;
        private const int MaxMessageLength = 100;
        private readonly Queue<string> lines = new Queue<string>(MaxLines);
        private TextMesh textMesh;
        private bool firstFrameReached;

        private void Awake()
        {
            BootDiagnostics.SetStep("Scene camera initialized; waiting for first frame");
            var textObject = new GameObject("Boot Debug Overlay Text");
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = new Vector3(-0.75f, 0.62f, 0.8f);
            textMesh = textObject.AddComponent<TextMesh>();
            textMesh.anchor = TextAnchor.UpperLeft;
            textMesh.alignment = TextAlignment.Left;
            textMesh.fontSize = 32;
            textMesh.characterSize = 0.0035f;
            textMesh.fontStyle = FontStyle.Bold;
            textMesh.color = Color.white;
            RefreshText();
        }

        private void OnEnable()
        {
            Application.logMessageReceived += OnLogMessage;
            BootDiagnostics.StepChanged += RefreshText;
            RefreshText();
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= OnLogMessage;
            BootDiagnostics.StepChanged -= RefreshText;
        }

        private void LateUpdate()
        {
            if (firstFrameReached) return;
            firstFrameReached = true;
            BootDiagnostics.SetStep("First frame reached");
        }

        private void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            string prefix = type == LogType.Error || type == LogType.Exception || type == LogType.Assert
                ? "ERR"
                : type == LogType.Warning ? "WRN" : "LOG";
            string message = condition.Replace('\r', ' ').Replace('\n', ' ');
            if (message.Length > MaxMessageLength)
                message = message.Substring(0, MaxMessageLength - 3) + "...";
            if (lines.Count == MaxLines) lines.Dequeue();
            lines.Enqueue(prefix + ": " + message);
            RefreshText();
        }

        private void RefreshText()
        {
            if (textMesh == null) return;
            var output = new StringBuilder();
            output.Append("BOOT: ").Append(BootDiagnostics.CurrentStep);
            if (lines.Count == 0)
            {
                output.Append("\nWaiting for Unity logs...");
            }
            else
            {
                foreach (string line in lines) output.Append('\n').Append(line);
            }
            textMesh.text = output.ToString();
        }
    }
}
