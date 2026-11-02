using UnityEngine;
using UnityEditor;

public class SceneOrbitEditor : EditorWindow
{
    private Transform target;
    private SceneView sceneView;

    private bool orbitActive;
    private bool dragging;

    private float yaw;
    private float pitch;
    private float distance = 5f;

    private float orbitSpeed = 0.3f;
    private float zoomSpeed = 0.06f;

    [MenuItem("Tools/Scene Orbit")]
    public static void OpenWindow()
    {
        GetWindow<SceneOrbitEditor>("Scene Orbit");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnGUI()
    {
        target = (Transform)EditorGUILayout.ObjectField(
            "Target", target, typeof(Transform), true
        );

        if (GUILayout.Button("Use Selected Object"))
        {
            target = Selection.activeTransform;

            if (orbitActive && target != null)
                StartOrbit();
        }

        orbitSpeed = EditorGUILayout.Slider("Orbit Speed", orbitSpeed, 0.05f, 1f);
        zoomSpeed = EditorGUILayout.Slider("Zoom Speed", zoomSpeed, 0.01f, 0.2f);

        GUI.enabled = target != null;

        if (!orbitActive)
        {
            if (GUILayout.Button("Start Orbit"))
                StartOrbit();
        }
        else
        {
            if (GUILayout.Button("Stop Orbit"))
            {
                orbitActive = false;
                dragging = false;
            }
        }

        GUI.enabled = true;

        EditorGUILayout.HelpBox(
            "Left drag to orbit. Scroll to zoom. The camera stays still otherwise.",
            MessageType.Info
        );
    }

    private void StartOrbit()
    {
        sceneView = SceneView.lastActiveSceneView;

        if (sceneView == null || target == null)
            return;

        Vector3 angles = sceneView.rotation.eulerAngles;

        yaw = angles.y;
        pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -89f, 89f);
        distance = Mathf.Max(0.25f, sceneView.size);

        dragging = false;
        orbitActive = true;

        UpdateCamera();
    }

    private void OnSceneGUI(SceneView view)
    {
        if (!orbitActive || target == null || view != sceneView)
            return;

        Event e = Event.current;

        // blokerer normal markering mens orbit er aktiv
        int controlId = GUIUtility.GetControlID(FocusType.Passive);

        if (e.type == EventType.Layout)
            HandleUtility.AddDefaultControl(controlId);

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            dragging = true;
            e.Use();
        }
        else if (e.type == EventType.MouseUp && e.button == 0)
        {
            dragging = false;
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && dragging)
        {
            yaw += e.delta.x * orbitSpeed;
            pitch += e.delta.y * orbitSpeed;
            pitch = Mathf.Clamp(pitch, -89f, 89f);

            UpdateCamera();
            e.Use();
        }
        else if (e.type == EventType.ScrollWheel)
        {
            // zoomer uden at flytte punktet kameraet drejer omkring
            distance *= Mathf.Exp(e.delta.y * zoomSpeed);
            distance = Mathf.Clamp(distance, 0.25f, 1000f);

            UpdateCamera();
            e.Use();
        }
    }

    private void UpdateCamera()
    {
        if (sceneView == null || target == null)
            return;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        sceneView.LookAt(
            target.position,
            rotation,
            distance,
            false,
            true
        );

        sceneView.Repaint();
    }
}
