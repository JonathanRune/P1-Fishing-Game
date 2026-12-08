
using System.Collections.Generic;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class RuntimeConsole : MonoBehaviour
{
    private const float DoublePressTime = 0.35f;
    private const int MaxLogs = 1000;

    private static readonly List<LogEntry> logs = new();

    private bool isOpen;
    private bool showStackTrace;
    private bool autoScroll = true;

    private float lastPressTime = float.NegativeInfinity;
    private Vector2 scrollPosition;

    private GUIStyle logStyle;

    private struct LogEntry
    {
        public string message;
        public string stackTrace;
        public string timestamp;
        public LogType type;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitializeLogging()
    {
        logs.Clear();

        Application.logMessageReceived -= ReceiveLog;
        Application.logMessageReceived += ReceiveLog;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateConsole()
    {
        GameObject console = new GameObject("Runtime Console");

        console.AddComponent<RuntimeConsole>();

        DontDestroyOnLoad(console);

        console.hideFlags = HideFlags.HideInHierarchy;
    }

    private static void ReceiveLog(
        string message,
        string stackTrace,
        LogType type)
    {
        logs.Add(new LogEntry
        {
            message = message,
            stackTrace = stackTrace,
            timestamp = System.DateTime.Now.ToString("HH:mm:ss"),
            type = type
        });

        if (logs.Count > MaxLogs)
            logs.RemoveAt(0);
    }

    private void Update()
    {
        bool pressed = false;

#if ENABLE_INPUT_SYSTEM
        pressed = Keyboard.current != null &&
                  Keyboard.current.pKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        pressed = Input.GetKeyDown(KeyCode.P);
#endif

        if (!pressed)
            return;

        if (Time.unscaledTime - lastPressTime <= DoublePressTime)
        {
            isOpen = !isOpen;
            lastPressTime = float.NegativeInfinity;
        }
        else
        {
            lastPressTime = Time.unscaledTime;
        }
    }

    private void OnGUI()
    {
        if (!isOpen)
            return;

        logStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
            richText = false
        };

        Rect consoleRect = new Rect(
            20,
            20,
            Screen.width - 40,
            Screen.height * 0.65f
        );

        Color originalColor = GUI.color;

        GUI.color = new Color(0.035f, 0.035f, 0.035f, 0.97f);
        GUI.DrawTexture(consoleRect, Texture2D.whiteTexture);
        GUI.color = originalColor;

        GUILayout.BeginArea(consoleRect);
        GUILayout.BeginVertical(GUI.skin.box);

        GUILayout.BeginHorizontal();

        GUILayout.Label($"DEVELOPER CONSOLE ({logs.Count})");

        GUILayout.FlexibleSpace();

        autoScroll = GUILayout.Toggle(
            autoScroll, "Auto Scroll");

        showStackTrace = GUILayout.Toggle(
            showStackTrace, "Stack Traces");

        if (GUILayout.Button("Clear", GUILayout.Width(70)))
            logs.Clear();

        if (GUILayout.Button("Close", GUILayout.Width(70)))
            isOpen = false;

        GUILayout.EndHorizontal();

        GUILayout.Space(8);

        if (autoScroll)
            scrollPosition.y = 10000000f;

        scrollPosition = GUILayout.BeginScrollView(scrollPosition);

        foreach (LogEntry log in logs)
        {
            logStyle.normal.textColor = GetLogColor(log.type);

            GUILayout.Label(
                $"[{log.timestamp}] [{log.type}] {log.message}",
                logStyle
            );

            if (showStackTrace &&
                !string.IsNullOrEmpty(log.stackTrace))
            {
                logStyle.normal.textColor = Color.gray;

                GUILayout.Label(log.stackTrace, logStyle);
            }

            GUILayout.Space(3);
        }

        GUILayout.EndScrollView();

        GUILayout.EndVertical();
        GUILayout.EndArea();

        GUI.color = originalColor;
    }

    private Color GetLogColor(LogType type)
    {
        switch (type)
        {
            case LogType.Warning:
                return new Color(1f, 0.8f, 0.25f);

            case LogType.Error:
            case LogType.Exception:
            case LogType.Assert:
                return new Color(1f, 0.35f, 0.35f);

            default:
                return new Color(0.85f, 0.85f, 0.85f);
        }
    }
}
