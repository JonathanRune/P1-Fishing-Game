using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Companion tool: copy scene hierarchies and remap serialized references as one batch.
public class SceneObjectTransfer : EditorWindow
{
    [SerializeField] private SceneAsset sourceAsset, destinationAsset;
    [SerializeField] private string objectNames = "FishingManager\nFishCaught";
    [SerializeField] private bool allowNameFallback = true;
    [SerializeField] private bool replaceExisting;
    [SerializeField] private bool abortOnUnresolved = true;
    private Vector2 reportScroll;
    private readonly List<string> report = new List<string>();
    private int remapped, unresolved;
    private bool failed;

    private sealed class TransferRoot
    {
        public GameObject source, existing, clone;
        public Transform parent;
        public int sibling;
        public string path;
    }

    [MenuItem("Tools/Scene Object Transfer")]
    private static void Open() => OpenWith(null, null);

    public static void OpenWith(SceneAsset source, SceneAsset destination)
    {
        var window = GetWindow<SceneObjectTransfer>("Scene Object Transfer");
        window.minSize = new Vector2(560, 420);
        if (source != null) window.sourceAsset = source;
        if (destination != null) window.destinationAsset = destination;
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Scene Object Transfer", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Copy entire GameObject hierarchies between scenes and remap references. Scenes are opened additively and left open. Destination changes are undoable and are not saved automatically. Source objects are not deleted.", MessageType.Info);
        sourceAsset = (SceneAsset)EditorGUILayout.ObjectField("Source Scene", sourceAsset, typeof(SceneAsset), false);
        destinationAsset = (SceneAsset)EditorGUILayout.ObjectField("Destination Scene", destinationAsset, typeof(SceneAsset), false);
        EditorGUILayout.LabelField("Objects to transfer (one name or full hierarchy path per line)");
        objectNames = EditorGUILayout.TextArea(objectNames, GUILayout.MinHeight(70));
        if (GUILayout.Button("Use Selected GameObjects"))
        {
            var selected = Selection.gameObjects.Where(g => g.scene.IsValid() && !EditorUtility.IsPersistent(g)).ToArray();
            if (selected.Length > 0)
            {
                objectNames = string.Join("\n", selected.Select(g => SceneInspectorComparer.GetHierarchyPath(g.transform)));
                string scenePath = selected[0].scene.path;
                if (selected.All(g => g.scene.path == scenePath)) sourceAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            }
        }
        allowNameFallback = EditorGUILayout.ToggleLeft("Allow unique name + component match if hierarchy path differs", allowNameFallback);
        replaceExisting = EditorGUILayout.ToggleLeft("Replace matching destination objects (redirect their incoming references)", replaceExisting);
        abortOnUnresolved = EditorGUILayout.ToggleLeft("Cancel the transfer if any reference cannot be safely resolved", abortOnUnresolved);
        if (!abortOnUnresolved) EditorGUILayout.HelpBox("Unresolved scene references will be cleared and listed in the report. Asset references are kept.", MessageType.Warning);
        using (new EditorGUI.DisabledScope(sourceAsset == null || destinationAsset == null || sourceAsset == destinationAsset || string.IsNullOrWhiteSpace(objectNames) || EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Copy Objects and Remap References", GUILayout.Height(32))) Transfer();
        if (report.Count == 0) return;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox($"{(failed ? "Transfer canceled / failed" : "Transfer finished")} | {remapped} references remapped | {unresolved} unresolved", failed || unresolved > 0 ? MessageType.Warning : MessageType.Info);
        if (GUILayout.Button("Copy Report")) EditorGUIUtility.systemCopyBuffer = string.Join("\n", report);
        reportScroll = EditorGUILayout.BeginScrollView(reportScroll);
        foreach (string line in report) EditorGUILayout.SelectableLabel(line, EditorStyles.wordWrappedLabel, GUILayout.Height(Mathf.Max(22, EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(line), Mathf.Max(200, position.width - 35)))));
        EditorGUILayout.EndScrollView();
    }

    private static Scene LoadScene(SceneAsset asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        Scene scene = SceneManager.GetSceneByPath(path);
        if (scene.IsValid() && scene.isLoaded) return scene;
        return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
    }

    private void Transfer()
    {
        report.Clear(); remapped = unresolved = 0; failed = false;
        reportScroll = Vector2.zero;
        Scene previousActive = SceneManager.GetActiveScene();
        int undoGroup = -1;
        try
        {
            Scene source = LoadScene(sourceAsset);
            Scene destination = LoadScene(destinationAsset);
            if (!source.IsValid() || !destination.IsValid() || source == destination) throw new InvalidOperationException("Select two different valid scenes.");
            var sourceIndex = new SceneInspectorComparer.SceneIndex(source);
            var destIndex = new SceneInspectorComparer.SceneIndex(destination);
            var selected = FindRoots(sourceIndex);
            var roots = new List<TransferRoot>();
            foreach (GameObject go in selected)
            {
                string path = SceneInspectorComparer.GetHierarchyPath(go.transform);
                Transform parent = null;
                if (go.transform.parent != null)
                {
                    string parentPath = SceneInspectorComparer.GetHierarchyPath(go.transform.parent);
                    if (!destIndex.objects.TryGetValue(parentPath, out GameObject destParent)) throw new InvalidOperationException("Destination parent missing: " + parentPath + ". Transfer its parent instead or create the matching parent first.");
                    parent = destParent.transform;
                }
                // A duplicated sibling name can make a newly copied root change identity.
                if (SiblingCount(go.transform, go.name) != 1) throw new InvalidOperationException("Selected object has duplicate sibling names: " + path + ". Rename the siblings or transfer their common parent.");
                destIndex.objects.TryGetValue(path, out GameObject old);
                if (CountNamedChildren(destination, parent, go.name) > 1) throw new InvalidOperationException("Ambiguous destination siblings: " + path);
                if (old != null && !replaceExisting) throw new InvalidOperationException("Destination already contains " + path + ". Enable Replace matching destination objects to replace it.");
                roots.Add(new TransferRoot { source = go, existing = old, parent = parent, path = path, sibling = old != null ? old.transform.GetSiblingIndex() : -1 });
            }
            // Avoid nesting a transferred object inside a destination subtree that will be destroyed.
            foreach (var root in roots)
                if (root.parent != null && roots.Any(r => r.existing != null && (root.parent == r.existing.transform || root.parent.IsChildOf(r.existing.transform))))
                    throw new InvalidOperationException("A destination parent is also being replaced. Transfer their common parent instead.");

            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Transfer scene GameObjects");
            var map = new Dictionary<Object, Object>();
            var copiedComponents = new List<KeyValuePair<Component, Component>>();
            var oldObjects = new HashSet<GameObject>();
            var replacementMap = new Dictionary<Object, Object>();
            SceneManager.SetActiveScene(destination);
            foreach (var root in roots)
            {
                root.clone = root.parent != null ? Object.Instantiate(root.source, root.parent, false) : Object.Instantiate(root.source);
                if (root.clone.transform.parent == null && root.clone.scene != destination) SceneManager.MoveGameObjectToScene(root.clone, destination);
                root.clone.name = root.source.name;
                Undo.RegisterCreatedObjectUndo(root.clone, "Copy " + root.source.name);
                if (PrefabUtility.IsPartOfPrefabInstance(root.source)) report.Add("NOTE: " + root.path + " is a prefab instance; verify prefab linkage in the copied hierarchy.");
                MapTree(root.source, root.clone, map, copiedComponents);
                if (root.existing != null)
                {
                    foreach (Transform t in root.existing.GetComponentsInChildren<Transform>(true)) oldObjects.Add(t.gameObject);
                    MapReplacementTree(root.existing, root.clone, replacementMap);
                }
                report.Add("COPIED: " + root.path + (root.existing != null ? " (replacement)" : ""));
            }
            // Work from original serialized values, not the clone's temporary cross-scene links.
            foreach (var pair in copiedComponents)
            {
                RemapComponent(pair.Key, pair.Value, original => Resolve(original, sourceIndex, destIndex, map, oldObjects), false);
            }
            // Existing destination components may point into the objects being replaced.
            if (oldObjects.Count > 0)
            {
                foreach (GameObject go in destIndex.objects.Values)
                {
                    if (oldObjects.Contains(go)) continue;
                    foreach (Component component in go.GetComponents<Component>())
                    {
                        if (component == null) continue;
                        RemapComponent(component, component, original => replacementMap.TryGetValue(original, out Object replacement) ? replacement : null, true, oldObjects);
                    }
                }
            }
            Undo.FlushUndoRecordObjects();
            if (abortOnUnresolved && unresolved > 0) throw new InvalidOperationException("Unresolved references found. No transferred changes will be kept. Read the report for the affected fields.");
            foreach (var root in roots)
            {
                if (root.existing == null) continue;
                Undo.DestroyObjectImmediate(root.existing);
                Undo.RecordObject(root.clone.transform, "Restore sibling order");
                root.clone.transform.SetSiblingIndex(root.sibling);
            }
            EditorSceneManager.MarkSceneDirty(destination);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(undoGroup);
            undoGroup = -1;
            Selection.objects = roots.Select(r => (Object)r.clone).ToArray();
            report.Add("SUCCESS: Destination modified but not saved. Inspect the results, then save the destination scene. Source objects remain in place.");
        }
        catch (Exception ex)
        {
            failed = true;
            if (undoGroup >= 0)
            {
                Undo.FlushUndoRecordObjects();
                Undo.RevertAllDownToGroup(undoGroup);
            }
            report.Add("CANCELED: " + ex.Message);
        }
        finally
        {
            if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
        }
    }

    private List<GameObject> FindRoots(SceneInspectorComparer.SceneIndex index)
    {
        var selected = new List<GameObject>();
        foreach (string raw in objectNames.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string name = raw.Trim();
            if (name.Length == 0) continue;
            GameObject go;
            if (name.StartsWith("/", StringComparison.Ordinal))
            {
                if (!index.objects.TryGetValue(name, out go)) throw new InvalidOperationException("Source hierarchy path not found: " + name);
            }
            else
            {
                var matches = index.objects.Values.Where(g => g.name == name).ToArray();
                if (matches.Length == 0) matches = index.objects.Values.Where(g => string.Equals(g.name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length != 1) throw new InvalidOperationException(matches.Length == 0 ? "Source object not found: " + name : "Multiple source objects named " + name + ". Use full hierarchy paths.");
                go = matches[0];
            }
            if (!selected.Contains(go)) selected.Add(go);
        }
        if (selected.Count == 0) throw new InvalidOperationException("No source objects selected.");
        return selected.Where(g => !selected.Any(other => other != g && g.transform.IsChildOf(other.transform))).ToList();
    }

    private static int SiblingCount(Transform t, string name) => CountNamedChildren(t.gameObject.scene, t.parent, name);
    private static int CountNamedChildren(Scene scene, Transform parent, string name)
    {
        if (parent == null) return scene.GetRootGameObjects().Count(g => g.name == name);
        int count = 0;
        foreach (Transform t in parent) if (t.name == name) count++;
        return count;
    }

    private void MapTree(GameObject source, GameObject clone, Dictionary<Object, Object> map, List<KeyValuePair<Component, Component>> pairs)
    {
        map.Add(source, clone);
        var sourceComponents = SceneInspectorComparer.GetComponentsByKey(source);
        var cloneComponents = SceneInspectorComparer.GetComponentsByKey(clone);
        foreach (var pair in sourceComponents)
        {
            if (pair.Value == null) { Issue("Missing script on " + source.name + "; its references cannot be remapped."); continue; }
            if (!cloneComponents.TryGetValue(pair.Key, out Component copy) || copy == null) throw new InvalidOperationException("Cloned component missing: " + source.name + " / " + pair.Key);
            map.Add(pair.Value, copy);
            pairs.Add(new KeyValuePair<Component, Component>(pair.Value, copy));
        }
        if (source.transform.childCount != clone.transform.childCount) throw new InvalidOperationException("Cloned child count differs: " + source.name);
        for (int i = 0; i < source.transform.childCount; i++)
        {
            var a = source.transform.GetChild(i).gameObject;
            var b = clone.transform.GetChild(i).gameObject;
            if (a.name != b.name) throw new InvalidOperationException("Cloned child hierarchy differs: " + source.name);
            MapTree(a, b, map, pairs);
        }
    }

    private static void MapReplacementTree(GameObject old, GameObject clone, Dictionary<Object, Object> map)
    {
        map[old] = clone;
        var components = SceneInspectorComparer.GetComponentsByKey(clone);
        foreach (var pair in SceneInspectorComparer.GetComponentsByKey(old))
            if (pair.Value != null && components.TryGetValue(pair.Key, out Component replacement) && replacement != null) map[pair.Value] = replacement;
        // Match same-name siblings by occurrence, not by their absolute child index.
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Transform child in old.transform)
        {
            occurrences.TryGetValue(child.name, out int occurrence);
            occurrences[child.name] = occurrence + 1;
            var candidates = new List<Transform>();
            foreach (Transform candidate in clone.transform) if (candidate.name == child.name) candidates.Add(candidate);
            if (occurrence < candidates.Count) MapReplacementTree(child.gameObject, candidates[occurrence].gameObject, map);
        }
    }

    private static GameObject Owner(Object value)
    {
        if (value is GameObject go) return go;
        if (value is Component component) return component.gameObject;
        return null;
    }

    private static Object Equivalent(Object source, GameObject target)
    {
        if (source is GameObject) return target;
        if (!(source is Component component)) return null;
        var keys = SceneInspectorComparer.GetComponentsByKey(component.gameObject);
        string key = keys.FirstOrDefault(pair => pair.Value == component).Key;
        if (key == null) return null;
        return SceneInspectorComparer.GetComponentsByKey(target).TryGetValue(key, out Component match) ? match : null;
    }

    private Object Resolve(Object original, SceneInspectorComparer.SceneIndex source, SceneInspectorComparer.SceneIndex destination, Dictionary<Object, Object> map, HashSet<GameObject> excluded)
    {
        if (original == null) return null;
        if (map.TryGetValue(original, out Object cloned)) return cloned;
        if (EditorUtility.IsPersistent(original)) return original;
        GameObject owner = Owner(original);
        if (owner == null || !source.references.ContainsKey(owner.GetEntityId())) return null;
        string path = SceneInspectorComparer.GetHierarchyPath(owner.transform);
        if (destination.objects.TryGetValue(path, out GameObject exact) && !excluded.Contains(exact))
        {
            Object match = Equivalent(original, exact);
            // An exact path with a missing component should not silently match another object.
            return match;
        }
        if (!allowNameFallback) return null;
        var candidates = destination.objects.Values.Where(g => !excluded.Contains(g) && g.name == owner.name).Select(g => Equivalent(original, g)).Where(o => o != null).Distinct().ToArray();
        if (candidates.Length != 1) return null;
        report.Add("NAME MATCH: " + path + " -> " + SceneInspectorComparer.GetHierarchyPath(Owner(candidates[0]).transform));
        return candidates[0];
    }

    private void Issue(string line) { unresolved++; report.Add("UNRESOLVED: " + line); }

    private void RemapComponent(Component original, Component target, Func<Object, Object> resolve, bool onlyOld, HashSet<GameObject> oldObjects = null)
    {
        string label = original.gameObject.name + " / " + original.GetType().Name;
        using (var from = new SerializedObject(original))
        using (var to = new SerializedObject(target))
        using (var p = from.GetIterator())
        {
            var visited = new HashSet<long>();
            bool enter = true, recorded = false;
            while (p.Next(enter))
            {
                enter = false;
                if (SceneInspectorComparer.IsInfrastructure(p.propertyPath)) continue;
                if (p.propertyType == SerializedPropertyType.Generic) { enter = true; continue; }
                if (p.propertyType == SerializedPropertyType.ManagedReference)
                {
                    enter = !string.IsNullOrEmpty(p.managedReferenceFullTypename) && visited.Add(p.managedReferenceId);
                    continue;
                }
                if (p.propertyType == SerializedPropertyType.ExposedReference)
                {
                    // ExposedReference can rely on a separate resolver such as a PlayableDirector.
                    if (!onlyOld) Issue(label + " / " + p.propertyPath + " (ExposedReference requires manual verification)");
                    continue;
                }
                if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                Object value = p.objectReferenceValue;
                if (onlyOld && (value == null || !oldObjects.Contains(Owner(value)))) continue;
                if (!onlyOld && value == null && p.objectReferenceEntityIdValue != EntityId.None)
                {
                    Issue(label + " / " + p.propertyPath + " (already missing in source)");
                    continue;
                }
                Object mapped = resolve(value);
                if (value != null && mapped == null) Issue(label + " / " + p.propertyPath + " -> " + value.name + " (" + value.GetType().Name + ")");
                using (var property = to.FindProperty(p.propertyPath))
                {
                    if (property == null || property.propertyType != SerializedPropertyType.ObjectReference) throw new InvalidOperationException("Destination property missing: " + label + " / " + p.propertyPath);
                    if (property.objectReferenceValue == mapped && !(mapped == null && property.objectReferenceEntityIdValue != EntityId.None))
                    {
                        if (value != null && mapped != null && value != mapped) remapped++;
                        continue;
                    }
                    if (!recorded) { Undo.RecordObject(target, "Remap scene references"); recorded = true; }
                    property.objectReferenceValue = mapped;
                    if (mapped != null && property.objectReferenceValue != mapped) throw new InvalidOperationException("Could not assign reference: " + label + " / " + p.propertyPath);
                    if (value != null && mapped != null && value != mapped) remapped++;
                }
            }
            if (recorded)
            {
                to.ApplyModifiedProperties();
                if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
        }
    }
}
