using System.Collections.Generic;
using UnityEngine;

public class WaypointValidator : MonoBehaviour
{
    [SerializeField]
    private LayerMask obstacleLayerMask;  // Assign the layer of buildings/obstacles in the Inspector

    [SerializeField]
    private float validationHeightOffset = 1.0f;  // Raise the raycast to avoid ground collision

    private void Start()
    {
        ValidateConnections();
    }

    // Validates all waypoint connections
    public void ValidateConnections()
    {
        VisGraphWaypointManager[] waypoints = FindObjectsOfType<VisGraphWaypointManager>();

        foreach (VisGraphWaypointManager waypoint in waypoints)
        {
            List<VisGraphConnection> validConnections = new List<VisGraphConnection>();

            foreach (VisGraphConnection connection in waypoint.Connections)
            {
                if (connection.ToNode != null)
                {
                    if (!IsObstructed(waypoint.transform.position, connection.ToNode.transform.position))
                    {
                        validConnections.Add(connection);
                    }
                    else
                    {
                        Debug.Log("Connection blocked between " + waypoint.gameObject.name + " and " + connection.ToNode.name);
                    }
                }
            }

            waypoint.connections = validConnections;
        }

        Debug.Log("Waypoint connections validated.");
    }

    // Checks if a direct path between two points is blocked
    private bool IsObstructed(Vector3 start, Vector3 end)
    {
        Vector3 startPos = start + Vector3.up * validationHeightOffset;
        Vector3 endPos = end + Vector3.up * validationHeightOffset;
        Vector3 direction = endPos - startPos;
        float distance = direction.magnitude;

        // Perform a raycast to check for obstacles
        return Physics.Raycast(startPos, direction.normalized, distance, obstacleLayerMask);
    }
}