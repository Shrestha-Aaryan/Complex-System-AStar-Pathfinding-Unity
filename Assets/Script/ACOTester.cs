using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using System.Collections; // Ensure to include this for TextMeshProUGUI support

public class ACOTester : MonoBehaviour
{
    private ACOCON MyACOCON;
    private List<GameObject> Waypoints = new List<GameObject>();
    private List<ACOConnection> Connections = new List<ACOConnection>();
    private List<ACOConnection> MyACORoute = new List<ACOConnection>();
    private Vector3 OffSet = new Vector3(0, 0.5f, 0);
    private float totalDistanceTraveled = 0f;
    [SerializeField] private GameObject StartNode;
    [SerializeField] private GameObject[] EndNodes;
    [SerializeField] private int MaxPathLength;
    [SerializeField] private float MoveSpeed = 2.0f;
    [SerializeField] private PathfindingTester pathfindingTester;
    [SerializeField] private MonoBehaviour ScriptToEnable;

    // Add TextMeshPro references
    [SerializeField] private TextMeshProUGUI timer; // Text for timer and stats
    [SerializeField] private TextMeshProUGUI collisionStatus; // Text for collision status

    // Expose Alpha, Beta, and Q as public fields
    [SerializeField] private float Alpha = 1.0f;
    [SerializeField] private float Beta = 0.0001f;
    [SerializeField] private float Q = 0.0006f;

    // Reference to the parcel prefab
    [SerializeField] private GameObject parcelPrefab;
    [SerializeField] private int minParcelsPerEndpoint = 1; // Minimum number of parcels per endpoint
    [SerializeField] private int maxParcelsPerEndpoint = 9; // Maximum number of parcels per endpoint
    [SerializeField] private LayerMask pickupLayerMask; // LayerMask in which the collectible can be picked up
    [Range(1, 9)] // Ensures the value is between 1 and 9 in the Inspector
    public int totalParcelsToPlace = 1;
    private int currentTargetIndex = 0;
    private bool isMoving = false;
    private float startTime;
    private Vector3 lastPosition;
    private float previousTime = 0f;
    private float velocity = 0f;
    private bool timerRunning = true;
    private Animator animator;
    private List<GameObject> attachedObjects = new List<GameObject>();
    public int parcelCount = 0;
    private bool wasReturningToStart = false;
    private float placeholderSpeed;
    private bool isStoppedByFasterAgent = false;
    private bool acoCompleted = false; // Flag to indicate if ACO has completed
    private int parcelInstantiatedCount = 0; // Counter to keep track of the number of parcels instantiated

    void Start()
    {
        animator = GetComponent<Animator>();
        StatusManager.Instance?.SetAgentName(gameObject.name); // Set agent name if StatusManager is not null
        StatusManager.Instance?.UpdateStatus("ACO Tester initialized.");

        // Initialize ACOCON with Alpha, Beta, and Q values
        MyACOCON = new ACOCON(Alpha, Beta, Q);

        if (StartNode == null || EndNodes == null || EndNodes.Length == 0)
        {
            Debug.LogError("StartNode or EndNodes are not properly assigned.");
            return;
        }

        VisGraphWaypointManager tmpWpM = StartNode.GetComponent<VisGraphWaypointManager>();
        if (tmpWpM == null)
        {
            Debug.LogError("StartNode is not a waypoint.");
            return;
        }

        GameObject[] GameObjectsWithWaypointTag = GameObject.FindGameObjectsWithTag("Waypoint");
        foreach (GameObject waypoint in GameObjectsWithWaypointTag)
        {
            VisGraphWaypointManager tmpWaypointCon = waypoint.GetComponent<VisGraphWaypointManager>();
            if (tmpWaypointCon)
            {
                Waypoints.Add(waypoint);
            }
        }

        foreach (GameObject waypoint in Waypoints)
        {
            VisGraphWaypointManager tmpWaypointCon = waypoint.GetComponent<VisGraphWaypointManager>();
            foreach (VisGraphConnection aVisGraphConnection in tmpWaypointCon.Connections)
            {
                ACOConnection aConnection = new ACOConnection();
                aConnection.SetConnection(waypoint, aVisGraphConnection.ToNode, MyACOCON.DefaultPheromone);
                Connections.Add(aConnection);
            }
        }

        if (Connections.Count == 0)
        {
            Debug.LogError("No valid connections found.");
            return;
        }

        MyACORoute = CalculateRouteThroughAllEndNodes();

        if (MyACORoute.Count > 0)
        {
            isMoving = true;
        }
        else
        {
            Debug.LogError("ACO did not return a valid path.");
        }

        startTime = Time.time;
        lastPosition = transform.position;
        UpdateTimerAndDistance(null); // Update initial status for the UI

        // Place parcels on endpoints
        PlaceParcelsOnEndpoints();
    }

    void Update()
    {
        if (isMoving && MyACORoute.Count > 0)
        {
            MoveAlongPath();
        }

        if (timerRunning)
        {
            UpdateRealTimeDistance();
        }

        if (timer != null) // Check if the timer TextMeshProUGUI is assigned in the Inspector
        {
            UpdateTimerAndDistance(null);
        }
        else
        {
            Debug.LogWarning("Timer is not assigned in the Inspector!");
        }
    }

    private void MoveAlongPath()
    {
        if (currentTargetIndex < MyACORoute.Count)
        {
            ACOConnection currentConnection = MyACORoute[currentTargetIndex];
            Vector3 targetPosition = currentConnection.ToNode.transform.position + OffSet;

            // Calculate the distance to the target for this frame
            float distanceThisFrame = Vector3.Distance(transform.position, targetPosition);

            // Rotate the character to look at the target position
            Vector3 direction = (targetPosition - transform.position).normalized;
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f); // Smooth rotation

            transform.position = Vector3.MoveTowards(transform.position, targetPosition, MoveSpeed * Time.deltaTime);

            // Check if the node has been reached
            if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
            {
                totalDistanceTraveled += distanceThisFrame; // Add distance traveled to total
                currentTargetIndex++;
            }

            // Update UI with cumulative distance and current node status
            UpdateTimerAndDistance(null);
            StatusManager.Instance?.UpdateStatus($"Moving to node {currentConnection.ToNode.name}");
        }
        else
        {
            isMoving = false;
            Debug.Log("Visited all end nodes!");

            if (pathfindingTester != null && MyACORoute.Count > 0)
            {
                GameObject lastEndpoint = MyACORoute[MyACORoute.Count - 1].ToNode;
                pathfindingTester.SetStartAndEndWaypoints(StartNode, lastEndpoint);
            }

            SwitchToAnotherScript();

            // Update status when all nodes are visited
            StatusManager.Instance?.UpdateStatus("Visited all end nodes.");
            acoCompleted = true; // Set the flag to indicate ACO has completed
        }
    }

    public void UpdateTimerAndDistance(string agentStatus = null)
    {
        // Track the elapsed time since the start
        float timeElapsed = Time.time - startTime;
        int minutes = Mathf.FloorToInt(timeElapsed / 60);
        int seconds = Mathf.FloorToInt(timeElapsed % 60);

        // Determine the agent's current status if no agentStatus is passed
        if (string.IsNullOrEmpty(agentStatus))  // If no status passed, determine automatically
        {
            if (isMoving)
            {
                agentStatus = "Moving";
            }
            else if (parcelCount > 0 && !isMoving)
            {
                agentStatus = "Using A* to return";
            }
            else if (parcelCount == 0)
            {
                agentStatus = "Returned to Start";
            }
            else
            {
                agentStatus = "Idle";
            }
        }

        // Update the timer text with the name of the object and the current status
        timer.text = $"Agent: {gameObject.name}\n" +
                     $"Time: {minutes:D2}:{seconds:D2}\n" +
                     $"Distance: {totalDistanceTraveled:F2} meters\n" +
                     $"Speed: {MoveSpeed:F2} m/s\n" +
                     $"Parcel Count: {parcelCount}\n" +
                     $"Alpha: {Alpha}\n" +
                     $"Beta: {Beta}\n" +
                     $"Q: {Q}\n" +
                     $"Status: {agentStatus}"; // Add the agent's status here

        // Update status manager with the relevant data
        StatusManager.Instance?.UpdateTime(timeElapsed);
        StatusManager.Instance?.UpdateDistance(totalDistanceTraveled);
        StatusManager.Instance?.UpdateSpeed(MoveSpeed);
        StatusManager.Instance?.UpdateParcelCount(parcelCount);
    }



    private void UpdateRealTimeDistance()
    {
        float distanceMoved = Vector3.Distance(transform.position, lastPosition);
        totalDistanceTraveled += distanceMoved;
        lastPosition = transform.position;

        if (distanceMoved > 0f)
        {
            float deltaTime = Time.time - previousTime;
            if (deltaTime > 0)
            {
                velocity = distanceMoved / deltaTime;
            }
        }
        else
        {
            velocity = 0f;
        }

        previousTime = Time.time;
    }

    private List<ACOConnection> CalculateRouteThroughAllEndNodes()
    {
        List<ACOConnection> completeRoute = new List<ACOConnection>();
        GameObject currentNode = StartNode;
        HashSet<GameObject> visitedNodes = new HashSet<GameObject>();

        while (visitedNodes.Count < EndNodes.Length)
        {
            ACOConnection closestConnection = null;
            float shortestDistance = float.MaxValue;

            foreach (var connection in Connections)
            {
                if (!visitedNodes.Contains(connection.ToNode) && connection.FromNode == currentNode && EndNodes.Contains(connection.ToNode))
                {
                    float distance = Vector3.Distance(currentNode.transform.position, connection.ToNode.transform.position);
                    if (distance < shortestDistance)
                    {
                        shortestDistance = distance;
                        closestConnection = connection;
                    }
                }
            }

            if (closestConnection != null)
            {
                completeRoute.Add(closestConnection);
                visitedNodes.Add(closestConnection.ToNode);
                currentNode = closestConnection.ToNode;
            }
            else
            {
                Debug.LogError("Could not find a path to all end nodes.");
                break;
            }
        }

        return completeRoute;
    }

    private void SwitchToAnotherScript()
    {
        Debug.Log("Switching scripts...");

        if (ScriptToEnable != null)
        {
            PathfindingTester pathfindingTesterScript = ScriptToEnable as PathfindingTester;
            if (pathfindingTesterScript != null)
            {
                float elapsedTime = Time.time - startTime;
                pathfindingTesterScript.SetInitialValues(elapsedTime, totalDistanceTraveled, MoveSpeed, parcelCount, collisionStatus.text);
                pathfindingTester.SetAttachedObjects(attachedObjects); // Pass the list of attached objects
                attachedObjects.Clear();
            }

            ScriptToEnable.enabled = true;
            Debug.Log($"Enabled {ScriptToEnable.GetType().Name}.");
        }
        else
        {
            Debug.LogWarning("No script specified to enable.");
        }
    }

    private void AttachObject(GameObject collectible)
    {
        if (collectible == null) return;

        float offsetDistance = 0.5f;
        float offsetHeight = 1.25f;

        // Calculate position based on index for stacking or arranging
        Vector3 offset = transform.forward * offsetDistance;
        Vector3 attachmentPosition = transform.position + offset + Vector3.up * (offsetHeight + attachedObjects.Count * 0.5f);

        collectible.transform.position = attachmentPosition;

        // Make object kinematic
        Rigidbody collectibleRB = collectible.GetComponent<Rigidbody>();
        if (collectibleRB != null)
        {
            collectibleRB.isKinematic = true;
        }

        // Disable collider
        Collider collectibleCollider = collectible.GetComponent<Collider>();
        if (collectibleCollider != null)
        {
            collectibleCollider.enabled = false;
        }

        // Parent the object to this transform
        collectible.transform.parent = transform;

        // Add to list of attached objects
        attachedObjects.Add(collectible);

        StatusManager.Instance?.UpdateStatus($"Collectible {attachedObjects.Count} picked up! Returning to start...");
    }

    private void DetachObjects()
    {
        if (attachedObjects.Count == 0) return;

        foreach (GameObject attachedObject in attachedObjects)
        {
            if (attachedObject == null) continue;

            // Remove parent
            attachedObject.transform.parent = null;

            // Make object dynamic again
            Rigidbody collectibleRB = attachedObject.GetComponent<Rigidbody>();
            if (collectibleRB != null)
            {
                collectibleRB.isKinematic = false;
            }

            // Enable collider
            Collider collectibleCollider = attachedObject.GetComponent<Collider>();
            if (collectibleCollider != null)
            {
                collectibleCollider.enabled = true;
            }

            // Move forward a bit
            attachedObject.transform.position += Vector3.forward * 1.5f;
            parcelCount--;
        }

        // Clear the list after detaching all objects
        attachedObjects.Clear();

        StatusManager.Instance?.UpdateStatus("All collectibles detached!");
    }

    private void OnCollisionEnter(Collision collision)
    {
        // if (collision.gameObject.CompareTag("collectible") && parcelCount < maxParcelsPerEndpoint && (pickupLayerMask.value & (1 << collision.gameObject.layer)) != 0)
        // {
        //     Debug.Log($"{gameObject.name}: Collision detected with {collision.gameObject.name}. Picking up parcel.");

        //     // Set animation states
        //     animator.SetBool("IsMoving", false);
        //     animator.SetBool("IsHoldingBoxAndRunning", true);
        //     animator.SetBool("IsIdle", false);
        //     animator.SetBool("IsDancing", false);

        //     AttachObject(collision.gameObject); // Attach the collectible

        //     float reductionFactor = MoveSpeed * 0.1f; // Reduce speed for each parcel
        //     MoveSpeed -= reductionFactor;
        //     parcelCount++;

        //     Debug.Log($"{gameObject.name}: Parcel count updated to {parcelCount}. Current speed reduced to {MoveSpeed}.");
        // }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("collectible") && parcelCount < 9 && (pickupLayerMask.value & (1 << other.gameObject.layer)) != 0)
        {
            Debug.Log($"{gameObject.name}: Collision detected with {other.gameObject.name}. Picking up parcel.");

            // Set animation states
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsHoldingBoxAndRunning", true);
            animator.SetBool("IsIdle", false);
            animator.SetBool("IsDancing", false);

            AttachObject(other.gameObject); // Attach the collectible

            float reductionFactor = MoveSpeed * 0.1f; // Reduce speed for each parcel
            MoveSpeed -= reductionFactor;
            parcelCount++;

            Debug.Log($"{gameObject.name}: Parcel count updated to {parcelCount}. Current speed reduced to {MoveSpeed}.");
        }

        // Check if the other object is another agent
        ACOTester otherAgent = other.GetComponent<ACOTester>();
        if (otherAgent != null)
        {
            // Compare velocities
            if (MoveSpeed < otherAgent.MoveSpeed)
            {
                collisionStatus.text = ($"Collision Status: {gameObject.name} with the speed of {this.MoveSpeed} moved aside to avoid collision with {otherAgent.gameObject.name} with the speed of {otherAgent.MoveSpeed}\n");
                // This agent is slower; stop and move to the right
                StopAndMoveRight();
                isStoppedByFasterAgent = true; // Set flag to indicate this agent is stopped
            }
            else
            {
                // Other agent is slower; no action needed as this agent continues
                Debug.Log($"{gameObject.name}: Continuing on path as faster agent.");
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Check if the other object is another agent
        ACOTester otherAgent = other.GetComponent<ACOTester>();
        if (otherAgent != null && isStoppedByFasterAgent)
        {
            // Resume movement when the faster agent exits
            ResumePath();
            isStoppedByFasterAgent = false; // Reset the flag
        }
    }

    private void StopAndMoveRight()
    {
        // Save the current state
        wasReturningToStart = isMoving;
        placeholderSpeed = MoveSpeed;
        MoveSpeed = 0;
        isMoving = false; // Stop movement

        // Move to the side
        Vector3 rightDirection = new Vector3(2f, 0, 0);
        transform.Translate(rightDirection); // Adjust distance as needed

        // Update animator
        animator.SetBool("IsMoving", false);
        animator.SetBool("IsHoldingBoxAndRunning", false);
        animator.SetBool("IsDancing", false);
        animator.SetBool("IsIdle", false);
        animator.SetBool("IsIdleAndHoldingBox", true);

        Debug.Log($"{gameObject.name}: Slower agent, moved to the right.");
    }

    private void ResumePath()
    {
        StartCoroutine(ResumeAfterDelay(3f)); // Call the coroutine with a 3-second delay
    }

    private IEnumerator ResumeAfterDelay(float delay)
    {
        // Wait for the specified delay
        yield return new WaitForSeconds(delay);
        animator.SetBool("IsIdleAndHoldingBox", false);
        // Restore the speed and movement state
        MoveSpeed = placeholderSpeed;
        Vector3 rightDirection = new Vector3(-2f, 0, 0);
        transform.Translate(rightDirection); // Adjust distance as needed

        isMoving = true;

        // Update animator
        animator.SetBool("IsIdle", false);
        animator.SetBool("IsMoving", true);

        Debug.Log($"{gameObject.name}: Resumed path after delay.");
    }

    void OnDrawGizmos()
    {
        if (MyACORoute.Count > 0)
        {
            for (int i = 0; i < MyACORoute.Count; i++)
            {
                Gizmos.color = (i == currentTargetIndex) ? Color.green : Color.white;
                Gizmos.DrawLine(
                    MyACORoute[i].FromNode.transform.position + OffSet,
                    MyACORoute[i].ToNode.transform.position + OffSet
                );
            }
        }
    }

    private void PlaceParcelsOnEndpoints()
    {
        if (EndNodes == null || EndNodes.Length == 0 || parcelPrefab == null)
        {
            Debug.LogError("EndNodes or parcelPrefab is not properly assigned.");
            return;
        }

        // Ensure there is at least one parcel per endpoint
        int totalEndpoints = EndNodes.Length;
        int remainingParcels = totalParcelsToPlace;

        foreach (GameObject endpoint in EndNodes)
        {
            if (remainingParcels <= 0)
                break;

            // Determine how many parcels to place at this endpoint
            int parcelsForThisEndpoint = Mathf.Max(
                1, // Ensure at least one parcel is placed at each endpoint
                Mathf.FloorToInt((float)remainingParcels / totalEndpoints) // Distribute remaining parcels evenly
            );

            parcelsForThisEndpoint = Mathf.Min(parcelsForThisEndpoint, remainingParcels); // Ensure we don't place more parcels than remaining

            for (int i = 0; i < parcelsForThisEndpoint; i++)
            {
                // Calculate position for the parcel
                Vector3 parcelPosition = endpoint.transform.position + new Vector3(0, i * 0.5f, 0); // Stack parcels vertically

                // Instantiate the parcel
                GameObject parcel = Instantiate(parcelPrefab, parcelPosition, Quaternion.identity);

                // Set the parcel's parent to the endpoint
                parcel.transform.parent = endpoint.transform;

                parcelInstantiatedCount++;
                remainingParcels--;

                // Stop if we've placed all parcels
                if (remainingParcels <= 0)
                    break;
            }

            totalEndpoints--; // Decrement the remaining endpoints to distribute parcels evenly
        }

        Debug.Log($"Placed {parcelInstantiatedCount} parcels across endpoints.");
    }
}
