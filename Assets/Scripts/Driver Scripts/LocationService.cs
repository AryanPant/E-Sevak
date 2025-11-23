using UnityEngine;
using System.Collections;

public class LocationService : MonoBehaviour
{
    private float currentLatitude = 28.5355f; // Default: IIT Roorkee
    private float currentLongitude = 77.8956f;
    private bool isLocationServiceRunning = false;
    
    [Header("Settings")]
    public float updateInterval = 5f;
    public float minimumDistanceChange = 10f;
    
    [Header("Editor Testing")]
    public bool useMockLocationInEditor = true; // ✅ NEW
    
    private DriverAPI driverAPI;
    private DriverSocketManager socketManager;
    private string currentRideId;
    
    void Awake()
    {
        driverAPI = GetComponent<DriverAPI>();
        socketManager = GetComponent<DriverSocketManager>();
    }
    
    public void StartLocationService()
    {
        // ✅ Check if running in Unity Editor
        #if UNITY_EDITOR
        if (useMockLocationInEditor)
        {
            Debug.Log("✅ Using mock location for Unity Editor");
            isLocationServiceRunning = true;
            InvokeRepeating("UpdateMockLocation", 0f, updateInterval);
            return;
        }
        #endif
        
        StartCoroutine(InitializeLocationService());
    }
    
    IEnumerator InitializeLocationService()
    {
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogWarning("❌ Location services not enabled - using default location");
            // Fall back to mock location instead of failing
            isLocationServiceRunning = true;
            InvokeRepeating("UpdateMockLocation", 0f, updateInterval);
            yield break;
        }
        
        Input.location.Start(5f, 5f);
        
        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }
        
        if (maxWait <= 0)
        {
            Debug.LogError("❌ Location initialization timed out - using default location");
            isLocationServiceRunning = true;
            InvokeRepeating("UpdateMockLocation", 0f, updateInterval);
            yield break;
        }
        
        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.LogError("❌ Location service failed - using default location");
            isLocationServiceRunning = true;
            InvokeRepeating("UpdateMockLocation", 0f, updateInterval);
            yield break;
        }
        
        isLocationServiceRunning = true;
        Debug.Log("✅ Real GPS location service started");
        InvokeRepeating("UpdateRealLocation", 0f, updateInterval);
    }
    
    // ✅ NEW: Mock location update (for testing)
    void UpdateMockLocation()
    {
        Debug.Log($"📍 Mock Location: {currentLatitude}, {currentLongitude}");
        
        // Update to database
        UpdateLocationToDB();
        
        // If on active ride, broadcast to customer
        if (!string.IsNullOrEmpty(currentRideId))
        {
            BroadcastLocationToCustomer();
        }
    }
    
    // Real GPS location update
    void UpdateRealLocation()
    {
        if (!isLocationServiceRunning) return;
        
        LocationInfo lastLocation = Input.location.lastData;
        currentLatitude = lastLocation.latitude;
        currentLongitude = lastLocation.longitude;
        
        Debug.Log($"📍 Real GPS Location: {currentLatitude}, {currentLongitude}");
        
        UpdateLocationToDB();
        
        if (!string.IsNullOrEmpty(currentRideId))
        {
            BroadcastLocationToCustomer();
        }
    }
    
    void UpdateLocationToDB()
    {
        if (driverAPI == null) return;
        
        float[] coords = new float[] { currentLongitude, currentLatitude };
        
        StartCoroutine(driverAPI.UpdateLocation(coords,
            () =>
            {
                Debug.Log("✅ Location updated to database");
            },
            (error) =>
            {
                Debug.LogError($"❌ Failed to update location: {error}");
            }
        ));
    }
    
    void BroadcastLocationToCustomer()
    {
        if (socketManager == null) return;
        
        float[] coords = new float[] { currentLongitude, currentLatitude };
        socketManager.SendLocationUpdate(currentRideId, coords);
        Debug.Log($"📡 Broadcasted location to ride {currentRideId}");
    }
    
    public float[] GetCurrentLocation()
    {
        return new float[] { currentLongitude, currentLatitude };
    }
    
    public bool IsRunning()
    {
        return isLocationServiceRunning;
    }
    
    public void SetActiveRide(string rideId)
    {
        currentRideId = rideId;
        Debug.Log($"🚗 Active ride set: {rideId}");
        UpdateMockLocation(); // Immediately update
    }
    
    public void ClearActiveRide()
    {
        currentRideId = null;
        Debug.Log("🚗 Active ride cleared");
    }
    
    public void StopLocationService()
    {
        if (isLocationServiceRunning)
        {
            Input.location.Stop();
            CancelInvoke("UpdateMockLocation");
            CancelInvoke("UpdateRealLocation");
            isLocationServiceRunning = false;
        }
    }
    
    // For manual testing
    public void SimulateLocation(float lat, float lon)
    {
        currentLatitude = lat;
        currentLongitude = lon;
        Debug.Log($"🎯 Simulated location set to: {lat}, {lon}");
        UpdateLocationToDB();
    }
    
    void OnDestroy()
    {
        StopLocationService();
    }
}