using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UIElements;
using System;

public class PathfindingTester : MonoBehaviour
{
    private Animator animator;
    private AStarManager AStarManager = new AStarManager();
    private List<GameObject> Waypoints = new List<GameObject>();
    private List<Connection> ConnectionArray = new List<Connection>();
    [SerializeField] private GameObject startWaypoint;
    [SerializeField] private GameObject endWaypoint;
    [SerializeField] private TextMeshProUGUI timer;
    [SerializeField] private TextMeshProUGUI collisionStatus;
    private SphereCollider sphereCollider;
    private float startTime;
    private float totalDistanceTravelled = 0f;
    private Vector3 lastPosition;
    private bool timerRunning = true;
    private string status = "Starting..."; // Status variable to display the current state
    Vector3 OffSet = new Vector3(0, 0.1f, 0);

    public float currentSpeed = 8;
    private float placeholderSpeed;
    public float startspeed;
    private int currentTarget = 0;
    [SerializeField] private bool agentMove = false;
    [SerializeField] private bool returningToStart = true;

    public GameObject attachedObject; // To track the currently attached object
    private float elapsedTime;

    private float previousTime = 0f;
    private float velocity = 0f; // To store the velocity of the movement
    [SerializeField]
    private int parcelCount = 0;
    [SerializeField] private List<GameObject> attachedObjects = new List<GameObject>();
    private bool wasReturningToStart = false; // Tracks if the agent was returning to start before stopping
    [SerializeField] private ACOTester aCOTester;


    void Start()
    {
        sphereCollider = gameObject.GetComponent<SphereCollider>();
        StatusManager.Instance?.SetAgentName(gameObject.name); // Set agent name if StatusManager is not null
        StatusManager.Instance?.UpdateStatus("Heading to pickup point...");
        startspeed = currentSpeed;
        animator = GetComponent<Animator>();

        if (startWaypoint == null || endWaypoint == null)
        {
            Debug.Log("No start or end waypoints.");
            return;
        }

        GameObject[] GameObjectsWithWaypointTag = GameObject.FindGameObjectsWithTag("Waypoint");
        foreach (GameObject waypoint in GameObjectsWithWaypointTag)
        {
            VisGraphWaypointManager tmpWaypointMan = waypoint.GetComponent<VisGraphWaypointManager>();
            if (tmpWaypointMan)
            {
                Waypoints.Add(waypoint);
            }
        }

        foreach (GameObject waypoint in Waypoints)
        {
            VisGraphWaypointManager tmpWaypointMan = waypoint.GetComponent<VisGraphWaypointManager>();
            foreach (VisGraphConnection aVisGraphConnection in tmpWaypointMan.Connections)
            {
                if (aVisGraphConnection.ToNode != null)
                {
                    Connection aConnection = new Connection();
                    aConnection.FromNode = waypoint;
                    aConnection.ToNode = aVisGraphConnection.ToNode;
                    AStarManager.AddConnection(aConnection);
                }
                else
                {
                    Debug.Log("Warning, " + waypoint.name + " has a missing to node for a connection!");
                }
            }
        }

        ConnectionArray = AStarManager.PathfindAStar(startWaypoint, endWaypoint);
        if (ConnectionArray.Count == 0)
        {
            Debug.Log("Warning, A* did not return a path between the start and end node.");
        }

        startTime = Time.time;
        lastPosition = transform.position;
        UpdateStatus("Heading to pickup point...");
    }

    void Update()
    {
        if (returningToStart)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsHoldingBoxAndRunning", true);
            animator.SetBool("IsIdle", false);
            animator.SetBool("IsDancing", false);
            MoveTowardsStart();

        }

        if (timerRunning)
        {
            UpdateRealTimeDistance();
            elapsedTime = Time.time - startTime;
        }

        if (timer != null) // Check if the timer TextMeshProUGUI is assigned in the Inspector
        {
            UpdateTimerAndDistance(elapsedTime);
        }
        else
        {
            Debug.LogWarning("Timer is not assigned in the Inspector!");
        }
    }

    // private void MoveTowardsTarget()
    // {
    //     if (currentTarget < ConnectionArray.Count)
    //     {
    //         Vector3 targetPosition = ConnectionArray[currentTarget].ToNode.transform.position;
    //         transform.LookAt(targetPosition);
    //         transform.Translate(Vector3.forward * currentSpeed * Time.deltaTime);

    //         if (Vector3.SqrMagnitude(transform.position - targetPosition) < 0.01f)
    //         {
    //             currentTarget++;
    //             if (currentTarget >= ConnectionArray.Count)
    //             {
    //                 agentMove = false;
    //                 returningToStart = true;
    //                 currentTarget = ConnectionArray.Count - 1;
    //                 UpdateStatus("Heading Back to Start");
    //             }
    //         }
    //     }
    // }
    private void MoveTowardsStart()
    {
        if (currentTarget >= 0 && currentTarget < ConnectionArray.Count)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsHoldingBoxAndRunning", true);
            animator.SetBool("IsIdle", false);
            animator.SetBool("IsDancing", false);
            Vector3 targetPosition = ConnectionArray[currentTarget].FromNode.transform.position;
            transform.LookAt(targetPosition);
            transform.Translate(Vector3.forward * currentSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPosition) < 1)
            {
                currentTarget--;
                if (currentTarget < 0)
                {
                    DetachObjects(); // Detach the object
                    returningToStart = false;
                    agentMove = false; // Stop the movement
                    currentSpeed = 0f; // Set speed to zero
                    animator.SetBool("IsMoving", false);
                    animator.SetBool("IsHoldingBoxAndRunning", false);
                    animator.SetBool("IsIdle", false);
                    animator.SetBool("IsDancing", true);
                    UpdateStatus("Task complete!");
                    aCOTester.parcelCount = 0;
                    aCOTester.UpdateTimerAndDistance("Returned to starting Point With Parcel");
                    StopTimer(); // Stop the timer once the agent is back at the start
                }
            }
        }
    }

    private void UpdateStatus(string newStatus)
    {
        StatusManager.Instance?.UpdateStatus(newStatus); // Ensure StatusManager is not null before calling
    }

    private void UpdateRealTimeDistance()
    {
        float distanceMoved = Vector3.Distance(transform.position, lastPosition);
        totalDistanceTravelled += distanceMoved;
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

    private void UpdateTimerAndDistance(float elapsedTime)
    {
        if (timer != null) // Check if the timer is assigned
        {
            string formattedTime = string.Format("{0:00}:{1:00}", Mathf.Floor(elapsedTime / 60), elapsedTime % 60);
            string formattedDistance = $"Distance: {totalDistanceTravelled:F2} meters";
            string formattedSpeed = $"Speed: {currentSpeed:F2} m/s";
            string formattedParcelCount = $"Parcel Count: {parcelCount}";

            StatusManager.Instance?.UpdateTime(elapsedTime);
            StatusManager.Instance?.UpdateDistance(totalDistanceTravelled);
            StatusManager.Instance?.UpdateSpeed(currentSpeed);
            StatusManager.Instance?.UpdateParcelCount(parcelCount);
        }
    }

    private void StopTimer()
    {
        timerRunning = false;
        Debug.Log("Timer stopped. Final distance: " + totalDistanceTravelled + " meters.");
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

        UpdateStatus($"Collectible {attachedObjects.Count} picked up! Returning to start...");
    }

    private void DetachObjects()
    {
        if (attachedObjects.Count == 0) return;


        foreach (GameObject attachedObject in attachedObjects)
        {
            sphereCollider.enabled = false;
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

        UpdateStatus("All collectibles detached!");
    }

    public void SetStartAndEndWaypoints(GameObject newStartWaypoint, GameObject newEndWaypoint)
    {
        startWaypoint = newStartWaypoint;
        endWaypoint = newEndWaypoint;

        // Recalculate the path using the new waypoints
        ConnectionArray = AStarManager.PathfindAStar(startWaypoint, endWaypoint);

        if (ConnectionArray.Count == 0)
        {
            Debug.LogWarning("Warning, A* did not return a path between the new start and end node.");
        }
        else
        {
            Debug.Log($"Path recalculated with {ConnectionArray.Count} connections.");
            currentTarget = 0;
            agentMove = true; // Start moving the agent again
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // if (collision.gameObject.CompareTag("collectible") && parcelCount < 9)
        // {
        //     Debug.Log($"{gameObject.name}: Collision detected with {collision.gameObject.name}. Picking up parcel.");

        //     // Set animation states
        //     animator.SetBool("IsMoving", false);
        //     animator.SetBool("IsHoldingBoxAndRunning", true);
        //     animator.SetBool("IsIdle", false);
        //     animator.SetBool("IsDancing", false);

        //     AttachObject(collision.gameObject); // Attach the collectible

        //     float reductionFactor = startspeed * 0.1f; // Reduce speed for each parcel
        //     currentSpeed -= reductionFactor;
        //     parcelCount++;

        //     Debug.Log($"{gameObject.name}: Parcel count updated to {parcelCount}. Current speed reduced to {currentSpeed}.");
        // }
    }

    private bool isStoppedByFasterAgent = false; // Flag to track if this agent is stopped by a faster agent

    private void OnTriggerEnter(Collider other)
    {
        // Check if the other object is another agent
        PathfindingTester otherAgent = other.GetComponent<PathfindingTester>();
        if (otherAgent != null)
        {
            // Compare velocities
            if (currentSpeed < otherAgent.currentSpeed)
            {
                collisionStatus.text = ($"Collision Status :{gameObject.name} with the speed of {this.currentSpeed} moved aside to avoid collision with {otherAgent.gameObject.name} with the speed of {otherAgent.currentSpeed}\n");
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
        PathfindingTester otherAgent = other.GetComponent<PathfindingTester>();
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
        wasReturningToStart = returningToStart;
        placeholderSpeed = currentSpeed;
        currentSpeed = 0;
        agentMove = false; // Stop movement
        returningToStart = true; // Temporarily clear returning state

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
        StartCoroutine(ResumeAfterDelay(3f)); // Call the coroutine with a 5-second delay
    }
    public void SetInitialValues(float elapsedTime, float totalDistanceTraveled, float moveSpeed, int parcelCount, string collisionStatusText)
    {
        startTime = Time.time - elapsedTime; // Adjust startTime to match the elapsed time
        totalDistanceTravelled = totalDistanceTraveled;
        currentSpeed = moveSpeed;
        this.parcelCount = parcelCount;
        collisionStatus.text = collisionStatusText;
        UpdateTimerAndDistance(elapsedTime); // Update the UI immediately
    }
    private IEnumerator ResumeAfterDelay(float delay)
    {
        // Wait for the specified delay
        yield return new WaitForSeconds(delay);
        animator.SetBool("IsIdleAndHoldingBox", false);
        // Restore the speed and movement state
        currentSpeed = placeholderSpeed;
        Vector3 rightDirection = new Vector3(-2f, 0, 0);
        transform.Translate(rightDirection); // Adjust distance as needed

        // Restore the correct state
        if (wasReturningToStart)
        {
            returningToStart = true;
        }
        else
        {
            if (agentMove == false)
            {
                returningToStart = true;
            }
            else if (agentMove == true)
            {
                agentMove = true;
            }
        }

        // Update animator
        animator.SetBool("IsIdle", false);
        animator.SetBool("IsMoving", true);

        Debug.Log($"{gameObject.name}: Resumed path after delay.");
    }


    void OnDrawGizmos()
    {
        foreach (Connection aConnection in ConnectionArray)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawLine((aConnection.FromNode.transform.position + OffSet),
                            (aConnection.ToNode.transform.position + OffSet));
        }
    }

    public void SetAttachedObjects(List<GameObject> newAttachedObjects)
    {
        attachedObjects = new List<GameObject>(newAttachedObjects); // Copy the list to the private field
                                                                    // Optionally, you can perform additional logic here if needed
    }
}
