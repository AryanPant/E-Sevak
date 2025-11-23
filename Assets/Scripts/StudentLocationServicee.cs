using UnityEngine;
using System.Collections;

public class StudentLocationService : MonoBehaviour
{
    private float currentLatitude = 28.5355f; // Default: IIT Roorkee
    private float currentLongitude = 77.8956f;
    private bool isLocationServiceRunning = false;
    private float locationAccuracy = 0f;
    
    public event System.Action<float, float, float> OnLocationUpdated; // lat, lon, accuracy
    
    public void StartLocationService()
    {
        StartCoroutine(InitializeLocationService());
    }
    
    IEnumerator InitializeLocationService()
    {
        // Check if location services are enabled
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogWarning("Location services not enabled by user");
            yield break;
        }
        
        // Start location service
        Input.location.Start(5f, 5f); // 5m accuracy, 5m update distance
        
        // Wait for initialization
        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }
        
        if (maxWait <= 0)
        {
            Debug.LogError("Location service initialization timed out");
            yield break;
        }
        
        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.LogError("Unable to determine device location");
            yield break;
        }
        
        isLocationServiceRunning = true;
        Debug.Log("✅ Student location service started");
        
        // Update location immediately
        UpdateLocation();
        
        // Continue updating
        InvokeRepeating("UpdateLocation", 2f, 2f); // Every 2 seconds
    }
    
    void UpdateLocation()
    {
        if (!isLocationServiceRunning) return;
        
        LocationInfo lastLocation = Input.location.lastData;
        currentLatitude = lastLocation.latitude;
        currentLongitude = lastLocation.longitude;
        locationAccuracy = lastLocation.horizontalAccuracy;
        
        Debug.Log($"📍 Student location: {currentLatitude}, {currentLongitude} (±{locationAccuracy}m)");
        
        // Trigger event for UI updates
        OnLocationUpdated?.Invoke(currentLatitude, currentLongitude, locationAccuracy);
    }
    
    public float[] GetCurrentLocation()
    {
        return new float[] { currentLongitude, currentLatitude };
    }
    
    public float GetAccuracy()
    {
        return locationAccuracy;
    }
    
    public bool IsRunning()
    {
        return isLocationServiceRunning;
    }
    
    public void StopLocationService()
    {
        if (isLocationServiceRunning)
        {
            Input.location.Stop();
            CancelInvoke("UpdateLocation");
            isLocationServiceRunning = false;
            Debug.Log("❌ Student location service stopped");
        }
    }
    
    // For testing without GPS
    public void SimulateLocation(float lat, float lon)
    {
        currentLatitude = lat;
        currentLongitude = lon;
        locationAccuracy = 10f;
        OnLocationUpdated?.Invoke(currentLatitude, currentLongitude, locationAccuracy);
    }
    
    void OnDestroy()
    {
        StopLocationService();
    }
}