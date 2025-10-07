using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TrackerManager : MonoBehaviour
{
    // Singleton instance
    public static TrackerManager Instance;

    // Tracked values
    public float ElapsedTime { get; private set; }
    public float TotalDistanceTravelled { get; private set; }
    public float CurrentSpeed { get; private set; }
    public int ParcelCount { get; private set; }

    // UI elements
    [SerializeField] private TextMeshProUGUI statusText;

    // Status variables
    private string agentName = "Agent";
    private string status = "Idle";

    // For calculating speed and distance
    private Vector3 lastPosition;
    private float lastUpdateTime;

    private void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Persist across scenes if needed
        }
        else
        {
            Destroy(gameObject);
        }

        // Initialize last position
        lastPosition = transform.position;
        lastUpdateTime = Time.time;
    }

    // Update called every frame
    private void Update()
    {
        // Update elapsed time
        ElapsedTime = Time.time - lastUpdateTime;

        // Update total distance traveled
        TotalDistanceTravelled += Vector3.Distance(lastPosition, transform.position);

        // Update current speed (distance traveled per second)
        CurrentSpeed = Vector3.Distance(lastPosition, transform.position) / Time.deltaTime;

        // Optionally, you can increment parcel count or any other variables here
        // UpdateParcelCount(ParcelCount);

        // Update the UI every frame
        UpdateUI();

        // Store the current position for the next frame
        lastPosition = transform.position;
    }

    // Tracker update methods
    public void UpdateElapsedTime(float time)
    {
        ElapsedTime = time;
        UpdateUI();
    }

    public void UpdateTotalDistance(float distance)
    {
        TotalDistanceTravelled = distance;
        UpdateUI();
    }

    public void UpdateCurrentSpeed(float speed)
    {
        CurrentSpeed = speed;
        UpdateUI();
    }

    public void UpdateParcelCount(int count)
    {
        ParcelCount = count;
        UpdateUI();
    }

    // Status update methods
    public void SetAgentName(string newAgentName)
    {
        agentName = newAgentName;
        UpdateUI();
    }

    public void UpdateStatus(string newStatus)
    {
        status = newStatus;
        UpdateUI();
    }

    // Reset tracker
    public void ResetTracker()
    {
        ElapsedTime = 0;
        TotalDistanceTravelled = 0;
        CurrentSpeed = 0;
        ParcelCount = 0;
        status = "Idle";
        UpdateUI();
    }

    // Update UI
    private void UpdateUI()
    {
        if (statusText != null)
        {
            string formattedTime = string.Format("{0:00}:{1:00}", Mathf.Floor(ElapsedTime / 60), ElapsedTime % 60);
            string formattedDistance = $"Distance: {TotalDistanceTravelled:F2} meters";
            string formattedSpeed = $"Speed: {CurrentSpeed:F2} m/s";
            string formattedParcelCount = $"Parcel Count: {ParcelCount}";

            statusText.text = $"{agentName} Status:\n{status}\nTime Taken: {formattedTime}\n{formattedDistance}\n{formattedSpeed}\n{formattedParcelCount}";
        }
    }
}
