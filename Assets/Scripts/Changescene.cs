using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public class Changescene : MonoBehaviour
{ 
    public Transform boat;
    public GameObject player;
    public string sceneName;
    private float distance;
    public float maxDistance = 5f;
    
    void FixedUpdate()
    { 
        distance = Vector3.Distance(boat.transform.position, player.transform.position);
        bool isNear = distance <= maxDistance;
        
        if (isNear == true)
        { 
            Debug.Log("ur Close");
            if (Input.GetKey(KeyCode.E))
            {
                Debug.Log("changed scene to: " + sceneName);
                SceneManager.LoadScene(sceneName:sceneName);
            }
        }
    }

}
