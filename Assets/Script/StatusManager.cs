using UnityEngine;
using TMPro;

public class StatusManager : MonoBehaviour
{
    public static StatusManager Instance; // Singleton instance for global access

    [SerializeField] private TextMeshProUGUI statusText; // Reference to the UI text element for status
    private string agentName = "Agent"; // Agent name
    private string status = "Idle"; // Current status
    private float elapsedTime = 0f; // Elapsed time
    private float totalDistance = 0f; // Total distance
    private float currentSpeed = 0f; // Current speed
    private int parcelCount = 0; // Parcel count

    private void Awake()
    {
        // Ensure only one instance of StatusManager exists
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Updates the agent's name.
    /// </summary>
    /// <param name="newAgentName">The agent's name.</param>
    public void SetAgentName(string newAgentName)
    {
        agentName = newAgentName;
        UpdateUI();
    }

    /// <summary>
    /// Updates the agent's status.
    /// </summary>
    /// <param name="newStatus">The new status to display.</param>
    public void UpdateStatus(string newStatus)
    {
        status = newStatus;
        UpdateUI();
    }

    /// <summary>
    /// Updates the elapsed time.
    /// </summary>
    /// <param name="time">The elapsed time in seconds.</param>
    public void UpdateTime(float time)
    {
        elapsedTime = time;
        UpdateUI();
    }

    /// <summary>
    /// Updates the total distance traveled.
    /// </summary>
    /// <param name="distance">The total distance in meters.</param>
    public void UpdateDistance(float distance)
    {
        totalDistance = distance;
        UpdateUI();
    }

    /// <summary>
    /// Updates the current speed.
    /// </summary>
    /// <param name="speed">The speed in meters per second.</param>
    public void UpdateSpeed(float speed)
    {
        currentSpeed = speed;
        UpdateUI();
    }

    /// <summary>
    /// Updates the parcel count.
    /// </summary>
    /// <param name="count">The number of parcels.</param>
    public void UpdateParcelCount(int count)
    {
        parcelCount = count;
        UpdateUI();
    }

    /// <summary>
    /// Updates the UI with the latest information.
    /// </summary>
    private void UpdateUI()
    {
        if (statusText != null)
        {
            string formattedTime = string.Format("{0:00}:{1:00}", Mathf.Floor(elapsedTime / 60), elapsedTime % 60);
            string formattedDistance = $"Distance: {totalDistance:F2} meters";
            string formattedSpeed = $"Speed: {currentSpeed:F2} m/s";
            string formattedParcelCount = $"Parcel Count: {parcelCount}";

            statusText.text = $"{agentName} Status:\n{status}\nTime Taken: {formattedTime}\n{formattedDistance}\n{formattedSpeed}\n{formattedParcelCount}";
        }
    }
}
