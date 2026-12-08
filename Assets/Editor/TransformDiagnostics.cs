#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public sealed class TransformDiagnostics : EditorWindow
{
    private enum Severity { High, Medium, Info }
    private sealed class Finding
    {
        public Severity severity;
        public GameObject target;
        public string location, message;
    }

    private readonly List<Finding> findings = new List<Finding>();
    private readonly List<string> captured = new List<string>();
    private Vector2 scroll, logScroll;
    private bool includePrefabs = true;
    private bool showInfo = true;
    private bool showLogs = true;
    private string search = "";
    private int sceneObjects, prefabObjects, prefabCount;
    private bool scanned, cancelled;

    [MenuItem("Tools/Diagnostics/Transform Diagnostics")]
    private static void Open()
    {
        var window = GetWindow<TransformDiagnostics>("Transform Diagnostics");
        window.minSize = new Vector2(560, 400);
    }

    private void OnEnable()
    {
        Application.logMessageReceived -= Capture;
        Application.logMessageReceived += Capture;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= Capture;
    }

    private void Capture(string message, string stack, LogType type)
    {
        if (message.IndexOf("SetSystemInterested", StringComparison.OrdinalIgnoreCase) < 0 &&
            message.IndexOf("SetIsDispatchInterested", StringComparison.OrdinalIgnoreCase) < 0 &&
            message.IndexOf("SetIsHierarchyDispatchInterested", StringComparison.OrdinalIgnoreCase) < 0)
            return;

        captured.Add(DateTime.Now.ToString("HH:mm:ss.fff") + " | " + type + "\n" + message + "\n" + stack);
        if (captured.Count > 100) captured.RemoveAt(0);
        Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Transform Diagnostics", EditorStyles.largeLabel);
        EditorGUILayout.HelpBox("Find suspicious component combinations associated with Transform registration errors. Scans are read-only; findings are suspects, not confirmed causes.", MessageType.Info);
        includePrefabs = EditorGUILayout.ToggleLeft("Also scan all prefab assets in Assets", includePrefabs);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Scan Objects", GUILayout.Height(30))) Scan();
            if (GUILayout.Button("Clear Results", GUILayout.Height(30), GUILayout.Width(110)))
            {
                findings.Clear(); scanned = false;
            }
        }
        if (scanned)
        {
            EditorGUILayout.LabelField($"Scene objects: {sceneObjects:N0}   |   Prefabs: {prefabCount:N0}   |   Prefab objects: {prefabObjects:N0}", EditorStyles.miniLabel);
            EditorGUILayout.LabelField($"High: {findings.Count(x => x.severity == Severity.High)}   |   Medium: {findings.Count(x => x.severity == Severity.Medium)}   |   Info: {findings.Count(x => x.severity == Severity.Info)}", EditorStyles.boldLabel);
            if (cancelled) EditorGUILayout.HelpBox("Scan cancelled. Results are partial.", MessageType.Warning);
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            search = EditorGUILayout.TextField("Filter", search);
            showInfo = GUILayout.Toggle(showInfo, "Show info", GUILayout.Width(85));
        }

        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        foreach (var f in findings)
        {
            if (!showInfo && f.severity == Severity.Info) continue;
            if (!string.IsNullOrEmpty(search) &&
                f.location.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 &&
                f.message.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var style = new GUIStyle(EditorStyles.boldLabel);
                    if (f.severity == Severity.High) style.normal.textColor = new Color(1f, .35f, .3f);
                    else if (f.severity == Severity.Medium) style.normal.textColor = new Color(.95f, .65f, .15f);
                    EditorGUILayout.LabelField(f.severity.ToString().ToUpperInvariant(), style, GUILayout.Width(65));
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(!f.target))
                    {
                        if (GUILayout.Button("Select", GUILayout.Width(65)))
                        {
                            Selection.activeObject = f.target;
                            EditorGUIUtility.PingObject(f.target);
                        }
                    }
                    if (GUILayout.Button("Copy Path", GUILayout.Width(80))) EditorGUIUtility.systemCopyBuffer = f.location;
                }
                EditorGUILayout.LabelField(f.message, EditorStyles.wordWrappedLabel);
                EditorGUILayout.SelectableLabel(f.location, EditorStyles.wordWrappedMiniLabel,
                    GUILayout.Height(Mathf.Max(22, EditorStyles.wordWrappedMiniLabel.CalcHeight(new GUIContent(f.location), position.width - 45))));
            }
        }
        if (scanned && findings.Count == 0)
            EditorGUILayout.HelpBox("No suspicious component combinations found in the scanned scope. This does not rule out runtime-created objects or an engine bug.", MessageType.Info);
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(5);
        showLogs = EditorGUILayout.Foldout(showLogs, $"Live Transform errors ({captured.Count})", true);
        if (showLogs)
        {
            EditorGUILayout.LabelField("Keep this window open when entering or leaving Play Mode. Capture uses the stack trace supplied by Unity.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Copy Captured Errors")) EditorGUIUtility.systemCopyBuffer = string.Join("\n\n", captured);
                if (GUILayout.Button("Clear Errors")) captured.Clear();
            }
            logScroll = EditorGUILayout.BeginScrollView(logScroll, GUILayout.Height(115));
            foreach (string entry in captured)
                EditorGUILayout.LabelField(entry, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }
    }

    private void Scan()
    {
        findings.Clear();
        sceneObjects = prefabObjects = prefabCount = 0;
        cancelled = false;
        scanned = true;
        try
        {
            // Includes inactive/hidden scene objects and DontDestroyOnLoad in Play Mode.
            foreach (var obj in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!obj || EditorUtility.IsPersistent(obj) || !obj.scene.IsValid() || !obj.scene.isLoaded) continue;
                if (EditorSceneManagementPreview(obj)) continue;
                sceneObjects++;
                Inspect(obj, "Scene: " + obj.scene.name + " / " + HierarchyPath(obj.transform));
            }
            if (includePrefabs)
            {
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (EditorUtility.DisplayCancelableProgressBar("Scanning prefab assets", path, (float)i / Mathf.Max(1, guids.Length)))
                    {
                        cancelled = true;
                        break;
                    }
                    var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!root) continue;
                    prefabCount++;
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        prefabObjects++;
                        Inspect(t.gameObject, path + " / " + HierarchyPath(t));
                    }
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            findings.Sort((a, b) => {
                int c = a.severity.CompareTo(b.severity);
                return c != 0 ? c : string.CompareOrdinal(a.location, b.location);
            });
            Repaint();
        }
    }

    private static bool EditorSceneManagementPreview(GameObject obj)
    {
        return UnityEditor.SceneManagement.EditorSceneManager.IsPreviewSceneObject(obj);
    }

    private void Inspect(GameObject obj, string location)
    {
        Component[] components = obj.GetComponents<Component>();
        var valid = components.Where(c => c != null).ToArray();
        var renderers = valid.OfType<Renderer>().ToArray();
        if (renderers.Length > 1)
            Add(Severity.High, obj, location, "Multiple Renderer components: " + string.Join(", ", renderers.Select(r => r.GetType().Name)));

        CheckCount<MeshFilter>(valid, obj, location, Severity.High);
        CheckCount<NavMeshObstacle>(valid, obj, location, Severity.High);
        CheckCount<NavMeshAgent>(valid, obj, location, Severity.High);
        CheckCount<Canvas>(valid, obj, location, Severity.High);
        CheckCount<CanvasRenderer>(valid, obj, location, Severity.High);
        CheckCount<Animator>(valid, obj, location, Severity.Medium);
        CheckCount<Rigidbody>(valid, obj, location, Severity.Medium);
        CheckCount<Rigidbody2D>(valid, obj, location, Severity.Medium);
        CheckCount<Camera>(valid, obj, location, Severity.Medium);
        CheckCount<Light>(valid, obj, location, Severity.Medium);

        if (valid.OfType<NavMeshAgent>().Any() && valid.OfType<NavMeshObstacle>().Any())
            Add(Severity.Medium, obj, location, "NavMeshAgent and NavMeshObstacle share this object. Verify they are not enabled simultaneously.");
        if (renderers.Length > 0 && valid.OfType<CanvasRenderer>().Any())
            Add(Severity.Info, obj, location, "Both a regular Renderer and CanvasRenderer are present. May be intentional; inspect if related to the error.");

        int missing = components.Length - valid.Length;
        if (missing > 0) Add(Severity.Medium, obj, location, $"{missing} missing or unresolved component(s). Not a direct diagnosis of this error.");

        foreach (var group in valid.GroupBy(c => c.GetEntityId()))
            if (group.Count() > 1) Add(Severity.High, obj, location, $"Repeated reference to the same {group.First().GetType().Name} component ({group.Count()} entries).");

        // Find inherited DisallowMultipleComponent rules, including sibling subclasses.
        var restricted = new Dictionary<Type, int>();
        foreach (var component in valid)
        {
            for (Type t = component.GetType(); t != null && typeof(Component).IsAssignableFrom(t); t = t.BaseType)
            {
                if (!Attribute.IsDefined(t, typeof(DisallowMultipleComponent), false)) continue;
                restricted.TryGetValue(t, out int count);
                restricted[t] = count + 1;
            }
        }
        foreach (var pair in restricted)
            if (pair.Value > 1) Add(Severity.High, obj, location, $"{pair.Value} components violate the DisallowMultipleComponent rule on {pair.Key.Name}.");
    }

    private void CheckCount<T>(Component[] components, GameObject obj, string location, Severity severity) where T : Component
    {
        int count = components.OfType<T>().Count();
        if (count > 1) Add(severity, obj, location, $"{count} {typeof(T).Name} components on one GameObject.");
    }

    private void Add(Severity severity, GameObject obj, string location, string message)
    {
        findings.Add(new Finding { severity = severity, target = obj, location = location, message = message });
    }

    private static string HierarchyPath(Transform t)
    {
        var names = new List<string>();
        while (t != null)
        {
            names.Add(t.name + " [" + t.GetSiblingIndex() + "]");
            t = t.parent;
        }
        names.Reverse();
        return string.Join(" / ", names);
    }
}
#endif
