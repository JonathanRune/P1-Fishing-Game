using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class SceneInspectorComparer : EditorWindow
{
    private SceneAsset sceneA, sceneB;
    private string objectFilter = "";
    private bool includeHidden = true;
    private Vector2 scroll;
    private readonly List<Difference> differences = new List<Difference>();
    private int comparedObjects, comparedComponents, skipped;
    private bool hasRun;
    private string error, resultA, resultB;
    private readonly List<string> warnings = new List<string>();

    private class Difference
    {
        public string path, component, property, a, b;
    }

    internal class SceneIndex
    {
        public readonly Dictionary<string, GameObject> objects = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        public readonly Dictionary<EntityId, string> references = new Dictionary<EntityId, string>();

        public SceneIndex(Scene scene)
        {
            AddSiblings(scene.GetRootGameObjects().OrderBy(go => go.transform.GetSiblingIndex()), "");
        }

        private void AddSiblings(IEnumerable<GameObject> siblings, string parent)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (GameObject go in siblings)
            {
                string name = EscapeName(go.name);
                counts.TryGetValue(name, out int count);
                counts[name] = ++count;
                string path = parent + "/" + name + (count > 1 ? " [" + count + "]" : "");
                objects.Add(path, go);
                references[go.GetEntityId()] = path + " (GameObject)";
                foreach (var pair in GetComponentsByKey(go))
                    if (pair.Value != null) references[pair.Value.GetEntityId()] = path + " (" + pair.Key + ")";
                var children = new List<GameObject>();
                foreach (Transform child in go.transform) children.Add(child.gameObject);
                AddSiblings(children, path);
            }
        }
    }

    [MenuItem("Tools/Scene Inspector Comparer")]
    private static void Open()
    {
        GetWindow<SceneInspectorComparer>("Scene Inspector Comparer").minSize = new Vector2(620, 340);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Scene Inspector Comparer", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Compare saved scenes without replacing the open scene. Objects are matched by hierarchy path. Leave the filter blank to compare everything.", MessageType.Info);
        sceneA = (SceneAsset)EditorGUILayout.ObjectField("Scene A", sceneA, typeof(SceneAsset), false);
        sceneB = (SceneAsset)EditorGUILayout.ObjectField("Scene B", sceneB, typeof(SceneAsset), false);
        using (new EditorGUILayout.HorizontalScope())
        {
            objectFilter = EditorGUILayout.TextField("Object name / path", objectFilter);
            if (GUILayout.Button("Use Selected", GUILayout.Width(100)) && Selection.activeGameObject != null)
                objectFilter = GetHierarchyPath(Selection.activeGameObject.transform);
        }
        includeHidden = EditorGUILayout.ToggleLeft("Include hidden serialized fields (more thorough)", includeHidden);
        using (new EditorGUI.DisabledScope(sceneA == null || sceneB == null || EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Compare Scenes", GUILayout.Height(30))) Compare();

        if (GUILayout.Button("Transfer GameObjects / Remap References")) SceneObjectTransfer.OpenWith(sceneA, sceneB);

        if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
        if (!hasRun) return;

        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField($"{differences.Count} differences | {comparedObjects} matched objects | {comparedComponents} matched components", EditorStyles.boldLabel);
            if (GUILayout.Button("Copy Report", GUILayout.Width(95))) EditorGUIUtility.systemCopyBuffer = BuildReport();
        }
        EditorGUILayout.LabelField("A: " + resultA + "    B: " + resultB, EditorStyles.wordWrappedMiniLabel);
        if (skipped > 0) EditorGUILayout.HelpBox($"{skipped} comparison warnings. Some values could not be verified. See warnings below or copy the report.", MessageType.Warning);
        if (differences.Count == 0 && comparedObjects > 0 && skipped == 0 && string.IsNullOrEmpty(error))
            EditorGUILayout.HelpBox("No differences found in the compared serialized values.", MessageType.Info);
        if (differences.Count == 0 && comparedObjects == 0 && string.IsNullOrEmpty(error))
            EditorGUILayout.HelpBox("No matching objects found. Try a different filter.", MessageType.Warning);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (Difference d in differences)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(d.path, EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.LabelField(d.component + " / " + d.property, EditorStyles.wordWrappedLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawValue("Scene A", d.a);
                    DrawValue("Scene B", d.b);
                }
            }
        }
        foreach (string warning in warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
        EditorGUILayout.EndScrollView();
    }

    private static void DrawValue(string label, string value)
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            var content = new GUIContent(value ?? "");
            float width = Mathf.Max(120, (EditorGUIUtility.currentViewWidth - 65) / 2f);
            var style = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            float height = Mathf.Clamp(style.CalcHeight(content, width), 24, 180);
            EditorGUILayout.SelectableLabel(value ?? "", style, GUILayout.Height(height), GUILayout.Width(width));
        }
    }

    private void Compare()
    {
        differences.Clear(); warnings.Clear(); error = null;
        comparedObjects = comparedComponents = skipped = 0;
        hasRun = true; scroll = Vector2.zero;
        resultA = AssetDatabase.GetAssetPath(sceneA); resultB = AssetDatabase.GetAssetPath(sceneB);
        Scene a = default, b = default;
        try
        {
            a = EditorSceneManager.OpenPreviewScene(resultA);
            b = EditorSceneManager.OpenPreviewScene(resultB);
            if (!a.IsValid() || !b.IsValid()) throw new InvalidOperationException("Could not load one of the preview scenes.");
            var indexA = new SceneIndex(a);
            var indexB = new SceneIndex(b);
            foreach (string path in UnionKeys(indexA.objects, indexB.objects))
            {
                indexA.objects.TryGetValue(path, out GameObject goA);
                indexB.objects.TryGetValue(path, out GameObject goB);
                if (!Matches(path, goA, goB)) continue;
                if (goA == null || goB == null)
                {
                    Add(path, "GameObject", "Presence", goA == null ? "Missing" : "Exists", goB == null ? "Missing" : "Exists");
                    continue;
                }
                comparedObjects++;
                CompareGameObjects(path, goA, goB, indexA, indexB);
            }
        }
        catch (Exception ex) { error = "Comparison incomplete: " + ex.Message; Debug.LogException(ex); }
        finally
        {
            if (b.IsValid()) EditorSceneManager.ClosePreviewScene(b);
            if (a.IsValid()) EditorSceneManager.ClosePreviewScene(a);
        }
    }

    private bool Matches(string path, GameObject a, GameObject b)
    {
        string filter = objectFilter.Trim();
        if (filter.Length == 0) return true;
        if (filter.StartsWith("/", StringComparison.Ordinal)) return path.Equals(filter, StringComparison.Ordinal);
        return path.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
            (a != null && a.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) ||
            (b != null && b.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private void CompareGameObjects(string path, GameObject a, GameObject b, SceneIndex ia, SceneIndex ib)
    {
        CompareText(path, "GameObject", "Active Self", a.activeSelf.ToString(), b.activeSelf.ToString());
        CompareText(path, "GameObject", "Tag", a.tag, b.tag);
        CompareText(path, "GameObject", "Layer", FormatLayer(a.layer), FormatLayer(b.layer));
        CompareText(path, "GameObject", "Static Flags", GameObjectUtility.GetStaticEditorFlags(a).ToString(), GameObjectUtility.GetStaticEditorFlags(b).ToString());
        var ca = GetComponentsByKey(a); var cb = GetComponentsByKey(b);
        foreach (string key in UnionKeys(ca, cb))
        {
            bool existsA = ca.TryGetValue(key, out Component x), existsB = cb.TryGetValue(key, out Component y);
            if (!existsA || !existsB)
            {
                Add(path, key, "Component presence", existsA ? "Exists" : "Missing", existsB ? "Exists" : "Missing");
                continue;
            }
            if (x == null || y == null)
            {
                Warn(path + " / " + key + ": Missing script; its serialized values cannot be inspected.");
                continue;
            }
            comparedComponents++;
            try { CompareComponent(path, key, x, y, ia, ib); }
            catch (Exception ex) { Warn(path + " / " + key + ": " + ex.Message); }
        }
    }

    private void CompareComponent(string path, string name, Component a, Component b, SceneIndex ia, SceneIndex ib)
    {
        using (var sa = new SerializedObject(a))
        using (var sb = new SerializedObject(b))
        {
            var pa = ReadProperties(sa, out var aliasesA); var pb = ReadProperties(sb, out var aliasesB);
            try
            {
                foreach (string key in UnionKeys(pa, pb))
                {
                    bool hasA = pa.TryGetValue(key, out SerializedProperty x), hasB = pb.TryGetValue(key, out SerializedProperty y);
                    if (!hasA || !hasB)
                    {
                        Add(path, name, key, hasA ? Describe(x, ia) : "Property missing", hasB ? Describe(y, ib) : "Property missing");
                        continue;
                    }
                    try
                    {
                        bool equal;
                        if (x.propertyType != y.propertyType) equal = false;
                        else if (x.propertyType == SerializedPropertyType.ManagedReference)
                        {
                            string ax = Describe(x, ia) + (aliasesA.TryGetValue(key, out string aliasA) ? " -> " + aliasA : "");
                            string by = Describe(y, ib) + (aliasesB.TryGetValue(key, out string aliasB) ? " -> " + aliasB : "");
                            if (ax != by) Add(path, name, x.displayName + " (" + key + ")", ax, by);
                            continue;
                        }
                        else if (x.propertyType == SerializedPropertyType.ObjectReference || x.propertyType == SerializedPropertyType.ExposedReference)
                            equal = Describe(x, ia) == Describe(y, ib);
                        else equal = SerializedProperty.DataEquals(x, y);
                        if (!equal) Add(path, name, x.displayName + " (" + key + ")", Describe(x, ia), Describe(y, ib));
                    }
                    catch (Exception ex) { Warn(path + " / " + name + " / " + key + ": " + ex.Message); }
                }
            }
            finally
            {
                foreach (var p in pa.Values) p.Dispose();
                foreach (var p in pb.Values) p.Dispose();
            }
        }
    }

    private Dictionary<string, SerializedProperty> ReadProperties(SerializedObject so, out Dictionary<string, string> aliases)
    {
        var result = new Dictionary<string, SerializedProperty>(StringComparer.Ordinal);
        aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        var visitedManaged = new Dictionary<long, string>();
        using (var p = so.GetIterator())
        {
            bool enter = true;
            while (includeHidden ? p.Next(enter) : p.NextVisible(enter))
            {
                enter = false;
                if (IsInfrastructure(p.propertyPath)) continue;
                if (p.propertyType == SerializedPropertyType.Generic)
                {
                    enter = true;
                    continue;
                }
                if (p.propertyType == SerializedPropertyType.ManagedReference && !string.IsNullOrEmpty(p.managedReferenceFullTypename))
                {
                    if (visitedManaged.TryGetValue(p.managedReferenceId, out string firstPath)) aliases[p.propertyPath] = firstPath;
                    else { visitedManaged.Add(p.managedReferenceId, p.propertyPath); enter = true; }
                }
                result[p.propertyPath] = p.Copy();
            }
        }
        // These are displayed by custom native inspectors even when hidden from NextVisible.
        foreach (string key in new[] { "m_Enabled", "m_LocalPosition", "m_LocalRotation", "m_LocalScale", "m_AnchorMin", "m_AnchorMax", "m_AnchoredPosition", "m_SizeDelta", "m_Pivot" })
        {
            if (result.ContainsKey(key)) continue;
            var p = so.FindProperty(key);
            if (p != null) result.Add(key, p);
        }
        return result;
    }

    internal static bool IsInfrastructure(string path)
    {
        switch (path)
        {
            case "m_ObjectHideFlags": case "m_CorrespondingSourceObject": case "m_PrefabInstance":
            case "m_PrefabAsset": case "m_PrefabInternal": case "m_GameObject": case "m_Script":
            case "m_EditorClassIdentifier": case "m_Father": case "m_Children": case "m_RootOrder":
            case "m_LocalEulerAnglesHint": return true;
            default: return false;
        }
    }

    private static string Describe(SerializedProperty p, SceneIndex index)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.ObjectReference:
                return ReferenceName(p.objectReferenceValue, index, p.objectReferenceEntityIdValue != EntityId.None);
            case SerializedPropertyType.ExposedReference:
                return ReferenceName(p.exposedReferenceValue, index, false);
            case SerializedPropertyType.ManagedReference:
                return string.IsNullOrEmpty(p.managedReferenceFullTypename) ? "None" : p.managedReferenceFullTypename;
            case SerializedPropertyType.Enum:
                int i = p.enumValueIndex;
                return (i >= 0 && i < p.enumDisplayNames.Length ? p.enumDisplayNames[i] + " " : "") + "(" + p.intValue + ")";
            case SerializedPropertyType.ArraySize: return p.intValue.ToString();
            case SerializedPropertyType.FixedBufferSize: return p.fixedBufferSize.ToString();
            case SerializedPropertyType.AnimationCurve:
                var c = p.animationCurveValue;
                return $"Wrap: {c.preWrapMode}, {c.postWrapMode}\n" + string.Join("\n", c.keys.Select(k => $"t={F(k.time)}, value={F(k.value)}, in={F(k.inTangent)}, out={F(k.outTangent)}, weights={F(k.inWeight)}/{F(k.outWeight)}, mode={k.weightedMode}"));
            case SerializedPropertyType.Gradient:
                var g = p.gradientValue;
                return $"{g.mode}, {g.colorSpace}\n" + string.Join("\n", g.colorKeys.Select(k => F(k.time) + ": " + Format(k.color))) + "\nAlpha: " + string.Join(", ", g.alphaKeys.Select(k => F(k.time) + ": " + F(k.alpha)));
            default:
                try { return Format(p.boxedValue); }
                catch { return "[" + p.propertyType + ": value not displayable]"; }
        }
    }

    private static string ReferenceName(Object obj, SceneIndex index, bool missing)
    {
        if (obj == null) return missing ? "Missing reference" : "None";
        if (index.references.TryGetValue(obj.GetEntityId(), out string path)) return path;
        if (EditorUtility.IsPersistent(obj) && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string guid, out long id))
            return AssetDatabase.GetAssetPath(obj) + " / " + obj.name + " (" + obj.GetType().Name + ", " + guid + ":" + id + ")";
        return obj.name + " (" + obj.GetType().Name + ", " + GlobalObjectId.GetGlobalObjectIdSlow(obj) + ")";
    }

    private static string F(float x) => x.ToString("R", CultureInfo.InvariantCulture);
    private static string Format(object v)
    {
        switch (v)
        {
            case null: return "None";
            case string s: return "\"" + s + "\"";
            case float f: return F(f);
            case double d: return d.ToString("R", CultureInfo.InvariantCulture);
            case Vector2 x: return $"({F(x.x)}, {F(x.y)})";
            case Vector3 x: return $"({F(x.x)}, {F(x.y)}, {F(x.z)})";
            case Vector4 x: return $"({F(x.x)}, {F(x.y)}, {F(x.z)}, {F(x.w)})";
            case Quaternion q: return $"Euler {Format(q.eulerAngles)} | Quaternion ({F(q.x)}, {F(q.y)}, {F(q.z)}, {F(q.w)})";
            case Color c: return $"RGBA({F(c.r)}, {F(c.g)}, {F(c.b)}, {F(c.a)})";
            case Rect r: return $"x={F(r.x)}, y={F(r.y)}, w={F(r.width)}, h={F(r.height)}";
            case Bounds b: return $"Center {Format(b.center)}, Size {Format(b.size)}";
            case LayerMask mask: return mask.value.ToString();
            case IFormattable formattable: return formattable.ToString(null, CultureInfo.InvariantCulture);
            default: return v.ToString();
        }
    }

    internal static Dictionary<string, Component> GetComponentsByKey(GameObject go)
    {
        var result = new Dictionary<string, Component>(StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Component c in go.GetComponents<Component>())
        {
            string type = c == null ? "Missing Script" : c.GetType().FullName;
            counts.TryGetValue(type, out int n); counts[type] = ++n;
            result.Add(type + (n > 1 ? " [" + n + "]" : ""), c);
        }
        return result;
    }

    private static string EscapeName(string name) => name.Replace("%", "%25").Replace("/", "%2F").Replace("[", "%5B").Replace("]", "%5D");
    internal static string GetHierarchyPath(Transform t)
    {
        int occurrence = 1;
        if (t.parent != null)
        {
            for (int i = 0; i < t.GetSiblingIndex(); i++) if (t.parent.GetChild(i).name == t.name) occurrence++;
        }
        else if (t.gameObject.scene.IsValid())
        {
            foreach (GameObject root in t.gameObject.scene.GetRootGameObjects().OrderBy(go => go.transform.GetSiblingIndex()))
            {
                if (root == t.gameObject) break;
                if (root.name == t.name) occurrence++;
            }
        }
        string segment = EscapeName(t.name) + (occurrence > 1 ? " [" + occurrence + "]" : "");
        return (t.parent == null ? "" : GetHierarchyPath(t.parent)) + "/" + segment;
    }

    private static string FormatLayer(int layer) => layer + " (" + LayerMask.LayerToName(layer) + ")";
    private static IEnumerable<string> UnionKeys<T>(Dictionary<string, T> a, Dictionary<string, T> b) => a.Keys.Union(b.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal);
    private void CompareText(string path, string component, string property, string a, string b) { if (a != b) Add(path, component, property, a, b); }
    private void Add(string path, string component, string property, string a, string b) => differences.Add(new Difference { path = path, component = component, property = property, a = a, b = b });
    private void Warn(string message) { skipped++; warnings.Add(message); }
    private string BuildReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Scene Inspector Comparison").AppendLine("A: " + resultA).AppendLine("B: " + resultB);
        sb.AppendLine($"{differences.Count} differences, {comparedObjects} matched objects, {comparedComponents} matched components, {skipped} warnings.");
        if (!string.IsNullOrEmpty(error)) sb.AppendLine(error);
        foreach (var d in differences) sb.AppendLine($"\n{d.path}\n{d.component} / {d.property}\nA: {d.a}\nB: {d.b}");
        foreach (string warning in warnings) sb.AppendLine("WARNING: " + warning);
        return sb.ToString();
    }
}
