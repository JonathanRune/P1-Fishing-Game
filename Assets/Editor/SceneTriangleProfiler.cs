using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTriangleProfiler : EditorWindow
{
    private enum SortBy { Triangles, HierarchyTriangles, Vertices, Name }

    private sealed class Entry
    {
        public GameObject Object;
        public string Path;
        public string MeshNames = "";
        public long Triangles;
        public long Vertices;
        public long HierarchyTriangles;
    }

    private struct MeshCounts
    {
        public long Triangles;
        public long Vertices;
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly Dictionary<Mesh, MeshCounts> meshCache = new Dictionary<Mesh, MeshCounts>();
    private bool includeInactive;
    private bool includeDisabled;
    private bool includeSprites = true;
    private bool allLoadedScenes = true;
    private bool includeParents;
    private bool descending = true;
    private SortBy sortBy = SortBy.Triangles;
    private GameObject scope;
    private string search = "";
    private long totalTriangles;
    private long totalVertices;
    private int meshObjects;
    private Vector2 scroll;
    private string scannedAt = "Not scanned";

    [MenuItem("Tools/Scene Triangle Profiler")]
    private static void Open()
    {
        var window = GetWindow<SceneTriangleProfiler>("Triangle Profiler");
        window.minSize = new Vector2(640f, 340f);
        window.Scan();
    }

    private void OnEnable()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        Scan();
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
            Scan();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Scene Triangle Profiler", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Inspect mesh complexity per GameObject, including generated meshes in Play Mode.", EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.Space(4);

        GameObject previousScope = scope;
        EditorGUI.BeginChangeCheck();
        using (new EditorGUILayout.HorizontalScope())
        {
            allLoadedScenes = EditorGUILayout.ToggleLeft("All loaded scenes", allLoadedScenes, GUILayout.Width(135));
            includeInactive = EditorGUILayout.ToggleLeft("Inactive objects", includeInactive, GUILayout.Width(125));
            includeDisabled = EditorGUILayout.ToggleLeft("Disabled renderers", includeDisabled, GUILayout.Width(145));
            includeSprites = EditorGUILayout.ToggleLeft("Sprites", includeSprites, GUILayout.Width(80));
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            scope = (GameObject)EditorGUILayout.ObjectField("Limit to hierarchy", scope, typeof(GameObject), true);
            if (GUILayout.Button("Use Selected", GUILayout.Width(100)))
                scope = Selection.activeGameObject;
            if (GUILayout.Button("Clear", GUILayout.Width(55)))
                scope = null;
        }
        if (EditorGUI.EndChangeCheck() || previousScope != scope) Scan();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Refresh Scan", GUILayout.Width(110))) Scan();
            GUILayout.Label(scannedAt, EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Copy Report", GUILayout.Width(100))) CopyReport();
        }

        EditorGUILayout.Space(5);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField($"{totalTriangles:N0} triangles   |   {totalVertices:N0} vertices   |   {meshObjects:N0} geometry objects", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Totals count each object's geometry once, not every rendering pass.", EditorStyles.miniLabel);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            search = EditorGUILayout.TextField("Search", search);
            includeParents = EditorGUILayout.ToggleLeft("Show empty parents", includeParents, GUILayout.Width(145));
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            sortBy = (SortBy)EditorGUILayout.EnumPopup("Sort by", sortBy);
            if (GUILayout.Button(descending ? "Descending" : "Ascending", GUILayout.Width(95))) descending = !descending;
        }

        var visible = GetVisibleEntries();
        EditorGUILayout.LabelField($"{visible.Count:N0} matching objects", EditorStyles.miniLabel);
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label("GameObject / mesh", EditorStyles.miniBoldLabel, GUILayout.MinWidth(180), GUILayout.ExpandWidth(true));
            GUILayout.Label("Own tris", EditorStyles.miniBoldLabel, GUILayout.Width(85));
            GUILayout.Label("With children", EditorStyles.miniBoldLabel, GUILayout.Width(95));
            GUILayout.Label("Vertices", EditorStyles.miniBoldLabel, GUILayout.Width(80));
            GUILayout.Space(67);
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (Entry entry in visible)
        {
            if (!entry.Object) continue;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.MinWidth(180), GUILayout.ExpandWidth(true)))
                {
                    if (GUILayout.Button(new GUIContent(entry.Object.name, entry.Path), EditorStyles.label)) Select(entry.Object);
                    GUILayout.Label(new GUIContent(entry.Path, entry.Path), EditorStyles.miniLabel);
                    if (!string.IsNullOrEmpty(entry.MeshNames))
                        GUILayout.Label(new GUIContent(entry.MeshNames, entry.MeshNames), EditorStyles.miniLabel);
                }
                GUILayout.Label(entry.Triangles.ToString("N0"), GUILayout.Width(85));
                GUILayout.Label(entry.HierarchyTriangles.ToString("N0"), GUILayout.Width(95));
                GUILayout.Label(entry.Vertices.ToString("N0"), GUILayout.Width(80));
                if (GUILayout.Button("Select", GUILayout.Width(60))) Select(entry.Object);
            }
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("Own tris = geometry on this object. With children = its entire scanned branch (do not sum this column). LOD alternatives are counted if included; UI, terrain, particles and shader-generated geometry are not measured. This is not a camera-visible frame counter.", MessageType.Info);
    }

    private void Scan()
    {
        entries.Clear();
        meshCache.Clear();
        totalTriangles = totalVertices = 0;
        meshObjects = 0;

        // gennemgår enten det valgte hierarki eller de indlæste scener
        if (scope && scope.scene.IsValid() && scope.scene.isLoaded && !EditorSceneManager.IsPreviewScene(scope.scene))
        {
            ScanObject(scope.transform);
        }
        else if (allLoadedScenes)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) ScanScene(SceneManager.GetSceneAt(i));
        }
        else
        {
            ScanScene(SceneManager.GetActiveScene());
        }

        scannedAt = (EditorApplication.isPlaying ? "Play Mode" : "Edit Mode") + " | " + DateTime.Now.ToString("HH:mm:ss");
        Repaint();
    }

    private void ScanScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) return;
        foreach (GameObject root in scene.GetRootGameObjects()) ScanObject(root.transform);
    }

    private long ScanObject(Transform transform)
    {
        GameObject go = transform.gameObject;
        if (!includeInactive && !go.activeInHierarchy) return 0;

        var entry = new Entry { Object = go, Path = GetPath(transform) };
        var names = new List<string>();
        foreach (Renderer renderer in go.GetComponents<Renderer>())
        {
            if (!includeDisabled && (!renderer.enabled || renderer.forceRenderingOff)) continue;

            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned)
                mesh = skinned.sharedMesh;
            else if (renderer is MeshRenderer)
            {
                MeshFilter filter = go.GetComponent<MeshFilter>();
                if (filter) mesh = filter.sharedMesh;
            }
            else if (includeSprites && renderer is SpriteRenderer spriteRenderer && spriteRenderer.sprite)
            {
                // sprite data tæller det originale sprite mesh, ikke eventuelle tiled eller sliced udvidelser
                Sprite sprite = spriteRenderer.sprite;
                entry.Triangles += sprite.triangles.LongLength / 3;
                entry.Vertices += sprite.vertices.LongLength;
                names.Add(sprite.name + " (Sprite)");
            }

            if (!mesh) continue;
            MeshCounts count = CountMesh(mesh);
            entry.Triangles += count.Triangles;
            entry.Vertices += count.Vertices;
            names.Add(mesh.name);
        }

        entry.MeshNames = string.Join(", ", names.Distinct());
        entry.HierarchyTriangles = entry.Triangles;
        totalTriangles += entry.Triangles;
        totalVertices += entry.Vertices;
        if (names.Count > 0) meshObjects++;

        // summerer børnene uden at tælle dem igen i scenens total
        for (int i = 0; i < transform.childCount; i++)
            entry.HierarchyTriangles += ScanObject(transform.GetChild(i));

        if (names.Count > 0 || entry.HierarchyTriangles > 0) entries.Add(entry);
        return entry.HierarchyTriangles;
    }

    private MeshCounts CountMesh(Mesh mesh)
    {
        if (meshCache.TryGetValue(mesh, out MeshCounts result)) return result;
        result.Vertices = mesh.vertexCount;

        // læser antallet af indekser uden at kopiere hele trekantslisten
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            long indices = mesh.GetIndexCount(i);
            MeshTopology topology = mesh.GetTopology(i);
            if (topology == MeshTopology.Triangles) result.Triangles += indices / 3;
            else if (topology == MeshTopology.Quads) result.Triangles += (indices / 4) * 2;
        }

        meshCache.Add(mesh, result);
        return result;
    }

    private List<Entry> GetVisibleEntries()
    {
        IEnumerable<Entry> filtered = entries.Where(e => e.Object && (includeParents || !string.IsNullOrEmpty(e.MeshNames)));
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
        while (transform.parent)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return transform.gameObject.scene.name + "/" + path;
    }

    private static void Select(GameObject go)
    {
        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject(go);
    }

    private void CopyReport()
    {
        var report = new System.Text.StringBuilder();
        report.AppendLine($"Scene Triangle Profiler | {scannedAt}");
        report.AppendLine($"Scanned total: {totalTriangles:N0} triangles, {totalVertices:N0} vertices");
        report.AppendLine("Path\tOwn triangles\tWith children\tOwn vertices\tMeshes");
        foreach (Entry entry in GetVisibleEntries())
            report.AppendLine($"{entry.Path}\t{entry.Triangles}\t{entry.HierarchyTriangles}\t{entry.Vertices}\t{entry.MeshNames}");
        EditorGUIUtility.systemCopyBuffer = report.ToString();
        ShowNotification(new GUIContent("Report copied"));
    }
}
