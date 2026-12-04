using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// gemmer de originale mesh-tal før unity laver static batching, også når vinduet er lukket
[InitializeOnLoad]
internal static class TriangleProfilerSnapshot
{
    private const string SessionKey = "SceneTriangleProfiler.OriginalMeshes.v2";

    [Serializable]
    internal sealed class Record
    {
        public string key;
        public string meshName;
        public long triangles;
        public long vertices;
    }

    [Serializable]
    private sealed class Snapshot
    {
        public List<Record> records = new List<Record>();
    }

    static TriangleProfilerSnapshot()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) Capture();
    }

    internal static void Capture()
    {
        var snapshot = new Snapshot();
        var cache = new Dictionary<Mesh, MeshCount>();
        // medtager også inaktive objekter, da de kan blive aktiveret under spillet
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!IsUsableScene(scene)) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh || IsCombined(renderer, filter.sharedMesh)) continue;
                    Mesh mesh = filter.sharedMesh;
                    MeshCount count = CountMesh(mesh, cache);
                    snapshot.records.Add(new Record { key = Key(renderer), meshName = mesh.name, triangles = count.Triangles, vertices = count.Vertices });
                }
            }
        }
        // sessionstate bevarer data ved domain reload mellem edit mode og play mode
        SessionState.SetString(SessionKey, JsonUtility.ToJson(snapshot));
    }

    internal static Dictionary<string, Record> Load()
    {
        var result = new Dictionary<string, Record>(StringComparer.Ordinal);
        string json = SessionState.GetString(SessionKey, "");
        if (string.IsNullOrEmpty(json)) return result;
        try
        {
            Snapshot snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (snapshot?.records != null)
                foreach (Record record in snapshot.records)
                    if (record != null && !string.IsNullOrEmpty(record.key)) result[record.key] = record;
        }
        catch (Exception ex) { Debug.LogWarning("Triangle Profiler: Could not read original mesh snapshot: " + ex.Message); }
        return result;
    }

    internal static bool IsUsableScene(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded && !EditorSceneManager.IsPreviewScene(scene);
    }

    internal static bool IsCombined(Renderer renderer, Mesh mesh)
    {
        // bruger unitys batching-flag; navnet er kun ekstra beskyttelse mod kombinerede meshes
        return renderer.isPartOfStaticBatch || (mesh && mesh.name.StartsWith("Combined Mesh (root:", StringComparison.OrdinalIgnoreCase));
    }

    internal static string Key(MeshRenderer renderer)
    {
        // navn og sibling index gør det muligt at skelne mellem objekter med samme navn
        // ændringer i hierarkiet kan gøre nøglen ugyldig, og så rapporteres objektet som ukendt
        var parts = new Stack<string>();
        Transform current = renderer.transform;
        while (current)
        {
            parts.Push(current.GetSiblingIndex() + ":" + current.name.Length + ":" + current.name);
            current = current.parent;
        }
        Scene scene = renderer.gameObject.scene;
        string sceneKey = string.IsNullOrEmpty(scene.path) ? scene.name : scene.path;
        int occurrence = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene other = SceneManager.GetSceneAt(i);
            if (other == scene) break;
            string otherKey = string.IsNullOrEmpty(other.path) ? other.name : other.path;
            if (otherKey == sceneKey) occurrence++;
        }
        MeshRenderer[] renderers = renderer.GetComponents<MeshRenderer>();
        return sceneKey.Length + ":" + sceneKey + "#" + occurrence + "/" + string.Join("/", parts) + "#" + Array.IndexOf(renderers, renderer);
    }

    internal struct MeshCount
    {
        public long Triangles;
        public long Vertices;
    }

    internal static MeshCount CountMesh(Mesh mesh, Dictionary<Mesh, MeshCount> cache)
    {
        if (cache.TryGetValue(mesh, out MeshCount count)) return count;
        count.Vertices = mesh.vertexCount;
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            long indices = mesh.GetIndexCount(i);
            MeshTopology topology = mesh.GetTopology(i);
            if (topology == MeshTopology.Triangles) count.Triangles += indices / 3;
            else if (topology == MeshTopology.Quads) count.Triangles += indices / 4 * 2;
        }
        cache.Add(mesh, count);
        return count;
    }
}

public class SceneTriangleProfiler : EditorWindow
{
    private enum SortBy { Triangles, HierarchyTriangles, Vertices, Name }
    private enum FilterBy { All, StaticBatched, Unresolved, LiveGeometry }

    private sealed class Entry
    {
        public GameObject Object;
        public string Path;
        public string MeshNames;
        public long Triangles;
        public long Vertices;
        public long HierarchyTriangles;
        public int Unresolved;
        public int HierarchyUnresolved;
        public int Batched;
        public int Recovered;
        public bool HasGeometry;
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly Dictionary<Mesh, TriangleProfilerSnapshot.MeshCount> meshCache = new Dictionary<Mesh, TriangleProfilerSnapshot.MeshCount>();
    private Dictionary<string, TriangleProfilerSnapshot.Record> originals;
    private readonly HashSet<Mesh> combinedMeshes = new HashSet<Mesh>();
    [SerializeField] private bool includeInactive;
    [SerializeField] private bool includeDisabled;
    [SerializeField] private bool includeSprites = true;
    [SerializeField] private bool allLoadedScenes = true;
    [SerializeField] private bool includeParents;
    [SerializeField] private bool descending = true;
    [SerializeField] private SortBy sortBy = SortBy.Triangles;
    [SerializeField] private FilterBy filterBy;
    [SerializeField] private GameObject scope;
    [SerializeField] private string search = "";
    private long totalTriangles, totalVertices;
    private int meshObjects, batchedObjects, recoveredRenderers, unresolvedRenderers;
    private Vector2 scroll;
    private string scannedAt = "Not scanned";
    private bool showDetails;
    private static readonly Color BarColor = new Color(0.24f, 0.65f, 0.73f, 1f);

    [MenuItem("Tools/Scene Triangle Profiler")]
    private static void Open()
    {
        var window = GetWindow<SceneTriangleProfiler>("Triangle Profiler");
        window.minSize = new Vector2(700f, 420f);
        window.Scan();
    }

    private void OnEnable()
    {
        minSize = new Vector2(700f, 420f);
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        Scan();
    }

    private void OnDisable() { EditorApplication.playModeStateChanged -= OnPlayModeChanged; }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode) Scan();
    }

    private void OnGUI()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope())
            {
                GUILayout.Label("Scene Triangle Profiler", EditorStyles.largeLabel);
                GUILayout.Label(scannedAt, EditorStyles.miniLabel);
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Refresh scan", GUILayout.Width(110), GUILayout.Height(28))) Scan();
            if (GUILayout.Button("Copy report", GUILayout.Width(100), GUILayout.Height(28))) CopyReport();
        }
        EditorGUILayout.Space(4);
        DrawOverview();
        DrawFilters();
        DrawResults();
        showDetails = EditorGUILayout.Foldout(showDetails, "How these numbers are measured", true);
        if (showDetails)
        {
            EditorGUILayout.HelpBox("Counts original mesh geometry per object, not per rendering pass. Static-batched renderers use a snapshot from before Play Mode. Runtime-generated non-batched meshes are measured live. Unresolved geometry is excluded, never counted as zero or as the full batch. Hierarchy totals include children; do not sum them. Sprites use source geometry. UI, terrain, particles, LOD selection and shader-generated geometry are not measured as rendered workload. For exact frame costs, use the Frame Debugger or Profiler.", MessageType.Info);
        }
    }

    private void DrawOverview()
    {
        string qualifier = unresolvedRenderers > 0 ? "Known " : "";
        using (new EditorGUILayout.HorizontalScope())
        {
            DrawMetric(qualifier + "Triangles", totalTriangles.ToString("N0"), "Object geometry, not frame statistics");
            DrawMetric(qualifier + "Vertices", totalVertices.ToString("N0"), "Original mesh vertex counts");
            DrawMetric("Geometry objects", meshObjects.ToString("N0"), "Within the current scan scope");
        }
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            if (batchedObjects > 0)
            {
                GUILayout.Label($"Static batching: {batchedObjects:N0} objects  |  {combinedMeshes.Count:N0} combined meshes  |  {recoveredRenderers:N0} renderers recovered", EditorStyles.boldLabel);
                GUILayout.Label("Combined meshes are not added to the object totals.", EditorStyles.wordWrappedMiniLabel);
            }
            else GUILayout.Label("Static batching: no combined mesh renderers in this scan.", EditorStyles.miniLabel);
            if (unresolvedRenderers > 0)
                EditorGUILayout.HelpBox($"{unresolvedRenderers:N0} renderer(s) could not be matched to original geometry. Totals are incomplete. Stop Play Mode, enter it again, and refresh. Objects loaded or created later, or moved in the hierarchy, may still need an Edit Mode scan.", MessageType.Warning);
        }
        if (!EditorApplication.isPlaying)
            GUILayout.Label("Edit Mode: runtime-generated geometry may be missing. Enter Play Mode for a live scan.", EditorStyles.wordWrappedMiniLabel);
    }

    private static void DrawMetric(string label, string value, string tooltip)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.ExpandWidth(true)))
        {
            GUILayout.Label(new GUIContent(label, tooltip), EditorStyles.miniBoldLabel);
            var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 21, clipping = TextClipping.Clip };
            GUILayout.Label(value, style, GUILayout.Height(28));
        }
    }

    private void DrawFilters()
    {
        EditorGUILayout.Space(4);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GameObject previousScope = scope;
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                allLoadedScenes = EditorGUILayout.ToggleLeft("All loaded scenes", allLoadedScenes, GUILayout.Width(130));
                includeInactive = EditorGUILayout.ToggleLeft("Inactive objects", includeInactive, GUILayout.Width(115));
                includeDisabled = EditorGUILayout.ToggleLeft("Disabled renderers", includeDisabled, GUILayout.Width(140));
                includeSprites = EditorGUILayout.ToggleLeft("Sprites", includeSprites, GUILayout.Width(70));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Hierarchy scope", GUILayout.Width(105));
                scope = (GameObject)EditorGUILayout.ObjectField(scope, typeof(GameObject), true);
                if (GUILayout.Button("Use selected", GUILayout.Width(95))) scope = Selection.activeGameObject;
                if (GUILayout.Button("Clear", GUILayout.Width(50))) scope = null;
            }
            if (EditorGUI.EndChangeCheck() || previousScope != scope) Scan();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Search", GUILayout.Width(55));
                search = EditorGUILayout.TextField(search ?? "");
                if (GUILayout.Button("Clear", GUILayout.Width(50))) search = "";
                filterBy = (FilterBy)EditorGUILayout.EnumPopup(filterBy, GUILayout.Width(135));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Sort by", GUILayout.Width(55));
                sortBy = (SortBy)EditorGUILayout.EnumPopup(sortBy, GUILayout.Width(150));
                if (GUILayout.Button(descending ? "Highest first" : "Lowest first", GUILayout.Width(100))) descending = !descending;
                GUILayout.FlexibleSpace();
                includeParents = EditorGUILayout.ToggleLeft("Show empty parents", includeParents, GUILayout.Width(150));
            }
        }
    }

    private void DrawResults()
    {
        List<Entry> visible = GetVisibleEntries();
        GUILayout.Label($"{visible.Count:N0} matching objects  |  bars show share of known scene triangles", EditorStyles.miniLabel);
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label("GameObject / source", EditorStyles.miniBoldLabel, GUILayout.ExpandWidth(true));
            GUILayout.Label(new GUIContent("Own tris", "Original geometry on this object"), EditorStyles.miniBoldLabel, GUILayout.Width(90));
            GUILayout.Label(new GUIContent("With children", "Geometry on this object and its descendants"), EditorStyles.miniBoldLabel, GUILayout.Width(94));
            GUILayout.Label("Vertices", EditorStyles.miniBoldLabel, GUILayout.Width(84));
            GUILayout.Space(76);
        }
        scroll = EditorGUILayout.BeginScrollView(scroll, false, true);
        if (visible.Count == 0) EditorGUILayout.HelpBox("No matching objects. Try clearing the search or changing the scan filters.", MessageType.Info);
        foreach (Entry entry in visible)
        {
            if (!entry.Object) continue;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Max(170f, position.width - 385f)), GUILayout.ExpandWidth(false)))
                {
                    var nameStyle = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip };
                    var smallStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };
                    if (GUILayout.Button(new GUIContent(entry.Object.name, entry.Path), nameStyle, GUILayout.ExpandWidth(true))) Select(entry.Object);
                    GUILayout.Label(new GUIContent(entry.Path, entry.Path), smallStyle, GUILayout.ExpandWidth(true));
                    if (entry.HasGeometry)
                    {
                        string state = entry.Unresolved > 0 ? "BATCHED / UNRESOLVED" : entry.Batched > 0 ? "STATIC BATCH / ORIGINAL" : "LIVE MESH";
                        string source = state + "  |  " + entry.MeshNames;
                        GUILayout.Label(new GUIContent(source, source), smallStyle, GUILayout.ExpandWidth(true));
                        Rect bar = GUILayoutUtility.GetRect(1f, 5f, GUILayout.ExpandWidth(true));
                        EditorGUI.DrawRect(bar, new Color(0.5f, 0.5f, 0.5f, 0.18f));
                        float share = totalTriangles > 0 ? Mathf.Clamp01((float)((double)entry.Triangles / totalTriangles)) : 0f;
                        if (share > 0) EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width * share, bar.height), BarColor);
                    }
                }
                GUILayout.Label(FormatCount(entry.Triangles, entry.Unresolved), GUILayout.Width(90));
                GUILayout.Label(FormatCount(entry.HierarchyTriangles, entry.HierarchyUnresolved), GUILayout.Width(94));
                GUILayout.Label(FormatCount(entry.Vertices, entry.Unresolved), GUILayout.Width(84));
                if (GUILayout.Button("Select", GUILayout.Width(60))) Select(entry.Object);
            }
        }
        EditorGUILayout.EndScrollView();
        if (unresolvedRenderers > 0) GUILayout.Label("? = unknown; + ? = known subtotal plus unmeasured geometry", EditorStyles.miniLabel);
    }

    private static string FormatCount(long count, int unresolved)
    {
        return unresolved == 0 ? count.ToString("N0") : count == 0 ? "?" : count.ToString("N0") + " + ?";
    }

    private void Scan()
    {
        entries.Clear();
        meshCache.Clear();
        combinedMeshes.Clear();
        totalTriangles = totalVertices = 0;
        meshObjects = batchedObjects = recoveredRenderers = unresolvedRenderers = 0;
        originals = EditorApplication.isPlaying ? TriangleProfilerSnapshot.Load() : new Dictionary<string, TriangleProfilerSnapshot.Record>();
        if (scope && TriangleProfilerSnapshot.IsUsableScene(scope.scene)) ScanObject(scope.transform);
        else if (allLoadedScenes)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) ScanScene(SceneManager.GetSceneAt(i));
        }
        else ScanScene(SceneManager.GetActiveScene());
        scannedAt = (EditorApplication.isPlaying ? "Play Mode" : "Edit Mode") + "  |  Last scan " + DateTime.Now.ToString("HH:mm:ss");
        Repaint();
    }

    private void ScanScene(Scene scene)
    {
        if (!TriangleProfilerSnapshot.IsUsableScene(scene)) return;
        foreach (GameObject root in scene.GetRootGameObjects()) ScanObject(root.transform);
    }

    private Entry ScanObject(Transform transform)
    {
        GameObject go = transform.gameObject;
        if (!includeInactive && !go.activeInHierarchy) return null;
        var entry = new Entry { Object = go, Path = GetPath(transform) };
        var names = new List<string>();
        foreach (Renderer renderer in go.GetComponents<Renderer>())
        {
            if (!includeDisabled && (!renderer.enabled || renderer.forceRenderingOff)) continue;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
            else if (renderer is MeshRenderer meshRenderer)
            {
                MeshFilter filter = go.GetComponent<MeshFilter>();
                if (filter) mesh = filter.sharedMesh;
                if (TriangleProfilerSnapshot.IsCombined(renderer, mesh))
                {
                    entry.HasGeometry = true;
                    entry.Batched++;
                    if (mesh) combinedMeshes.Add(mesh);
                    // tæller aldrig hele det kombinerede mesh som ét objekts geometri
                    if (originals.TryGetValue(TriangleProfilerSnapshot.Key(meshRenderer), out var original))
                    {
                        entry.Triangles += original.triangles;
                        entry.Vertices += original.vertices;
                        entry.Recovered++;
                        names.Add(original.meshName);
                    }
                    else
                    {
                        entry.Unresolved++;
                        names.Add("Original mesh unavailable");
                    }
                    continue;
                }
            }
            else if (includeSprites && renderer is SpriteRenderer spriteRenderer && spriteRenderer.sprite)
            {
                Sprite sprite = spriteRenderer.sprite;
                entry.HasGeometry = true;
                entry.Triangles += sprite.triangles.LongLength / 3;
                entry.Vertices += sprite.vertices.LongLength;
                names.Add(sprite.name + " (Sprite)");
            }
            if (!mesh) continue;
            var count = TriangleProfilerSnapshot.CountMesh(mesh, meshCache);
            entry.HasGeometry = true;
            entry.Triangles += count.Triangles;
            entry.Vertices += count.Vertices;
            names.Add(mesh.name);
        }
        entry.MeshNames = string.Join(", ", names.Distinct());
        entry.HierarchyTriangles = entry.Triangles;
        entry.HierarchyUnresolved = entry.Unresolved;
        totalTriangles += entry.Triangles;
        totalVertices += entry.Vertices;
        if (entry.HasGeometry) meshObjects++;
        if (entry.Batched > 0) batchedObjects++;
        recoveredRenderers += entry.Recovered;
        unresolvedRenderers += entry.Unresolved;
        // summerer børnene uden at tælle deres geometri igen i scenens total
        for (int i = 0; i < transform.childCount; i++)
        {
            Entry child = ScanObject(transform.GetChild(i));
            if (child == null) continue;
            entry.HierarchyTriangles += child.HierarchyTriangles;
            entry.HierarchyUnresolved += child.HierarchyUnresolved;
        }
        if (entry.HasGeometry || entry.HierarchyTriangles > 0 || entry.HierarchyUnresolved > 0) entries.Add(entry);
        return entry;
    }

    private List<Entry> GetVisibleEntries()
    {
        IEnumerable<Entry> filtered = entries.Where(e => e.Object && (includeParents || e.HasGeometry));
        if (filterBy == FilterBy.StaticBatched) filtered = filtered.Where(e => e.Batched > 0);
        if (filterBy == FilterBy.Unresolved) filtered = filtered.Where(e => e.Unresolved > 0);
        if (filterBy == FilterBy.LiveGeometry) filtered = filtered.Where(e => e.HasGeometry && e.Batched == 0);
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            filtered = filtered.Where(e => e.Path.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 || e.MeshNames.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        IOrderedEnumerable<Entry> ordered;
        if (sortBy == SortBy.Name)
            ordered = descending ? filtered.OrderByDescending(e => e.Object.name, StringComparer.OrdinalIgnoreCase) : filtered.OrderBy(e => e.Object.name, StringComparer.OrdinalIgnoreCase);
        else
        {
            Func<Entry, long> key = e => sortBy == SortBy.HierarchyTriangles ? e.HierarchyTriangles : sortBy == SortBy.Vertices ? e.Vertices : e.Triangles;
            ordered = descending ? filtered.OrderByDescending(key) : filtered.OrderBy(key);
        }
        return ordered.ThenBy(e => e.Path, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string GetPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent) { transform = transform.parent; path = transform.name + "/" + path; }
        return transform.gameObject.scene.name + "/" + path;
    }

    private static void Select(GameObject go) { Selection.activeGameObject = go; EditorGUIUtility.PingObject(go); }

    private void CopyReport()
    {
        var report = new StringBuilder();
        report.AppendLine("Scene Triangle Profiler | " + scannedAt);
        report.AppendLine($"Known total: {totalTriangles:N0} triangles, {totalVertices:N0} vertices, {meshObjects:N0} geometry objects");
        report.AppendLine($"Static-batched objects: {batchedObjects}; combined meshes: {combinedMeshes.Count}; recovered renderers: {recoveredRenderers}; unresolved renderers: {unresolvedRenderers}");
        report.AppendLine("Original mesh geometry, not render-pass counts. ? indicates unknown geometry. Rows follow current search and filters; totals follow scan scope.");
        report.AppendLine("Path\tOwn triangles\tWith children\tOwn vertices\tBatch status\tOriginal/live meshes");
        foreach (Entry entry in GetVisibleEntries())
            report.AppendLine($"{entry.Path}\t{FormatCount(entry.Triangles, entry.Unresolved)}\t{FormatCount(entry.HierarchyTriangles, entry.HierarchyUnresolved)}\t{FormatCount(entry.Vertices, entry.Unresolved)}\t{(entry.Unresolved > 0 ? "Unresolved" : entry.Batched > 0 ? "Static batch / original" : "Live")}\t{entry.MeshNames}");
        EditorGUIUtility.systemCopyBuffer = report.ToString();
        ShowNotification(new GUIContent("Report copied"));
    }
}
