using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaypointContainer : MonoBehaviour
{
    public List<Transform> waypoints;
    // Start is called before the first frame update
    void Awake()
    {
        if (waypoints == null)
            waypoints = new List<Transform>();

        foreach (Transform tr in gameObject.GetComponentsInChildren<Transform>())
            waypoints.Add(tr);

        // Remove the container's own transform (always index 0)
        if (waypoints.Count > 0)
            waypoints.RemoveAt(0);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
