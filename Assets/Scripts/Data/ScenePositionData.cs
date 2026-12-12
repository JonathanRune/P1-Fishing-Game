using System;
using UnityEngine;

[Serializable]
public class ScenePositionData
{
    public string SceneName;

    public Vector3 Position;
    public Quaternion Rotation = Quaternion.identity;

    public Vector3 CameraPosition;
    public Quaternion CameraRotation = Quaternion.identity;

    public bool HasCameraData;
}