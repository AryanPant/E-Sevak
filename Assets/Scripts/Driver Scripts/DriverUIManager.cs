using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DriverUIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject dashboardPanel;
    public GameObject navigationPanel;
    
    [Header("Login")]
    public TMP_InputField phoneInput;
    public TMP_InputField passwordInput;
    public Button loginButton;
    public TMP_Text statusText;
    
    [Header("Dashboard - Header")]
    public TMP_Text welcomeText;
    public Toggle statusToggle;
    public Button logoutButton;
    
    [Header("Dashboard - Active Ride")]
    public TMP_Text activeRideDetails;
    public Button startTripButton;
    public Button completeRideButton;
    public Button cancelRideButton;
    
    [Header("Dashboard - Pending Rides")]
    public Button refreshButton;
    public Transform ridesListContent;
    public GameObject rideItemPrefab;
    
    [Header("Navigation")]
    public TMP_Text customerInfoText;
    public TMP_Text pickupLocationText;
    public TMP_Text destinationText;
    public Button navigationButton;
    
    private DriverAPI api;
    private DriverSocketManager socketManager;
    private LocationService locationService;
    
    private string currentRideId;
    private string driverName;
    private List<GameObject> rideItems = new List<GameObject>();
    
    void Start()
    {
        api = GetComponent<DriverAPI>();
        socketManager = GetComponent<DriverSocketManager>();
        locationService = GetComponent<LocationService>();
        
        // Button listeners
        loginButton.onClick.AddListener(OnLoginClick);
        logoutButton.onClick.AddListener(OnLogoutClick);
        statusToggle.onValueChanged.AddListener(OnStatusToggled);
        refreshButton.onClick.AddListener(OnRefreshClick);
        startTripButton.onClick.AddListener(OnStartTripClick);
        completeRideButton.onClick.AddListener(OnCompleteRideClick);
        cancelRideButton.onClick.AddListener(OnCancelRideClick);
        navigationButton.onClick.AddListener(OnNavigationClick);
        
        // Initial state
        ShowLoginPanel();
        startTripButton.interactable = false;
        completeRideButton.interactable = false;
        cancelRideButton.interactable = false;
        
        // Socket events
        socketManager.OnNewRideRequest += OnNewRideNotification;
        socketManager.OnRideTaken += OnRideTakenByOther; // ✅ NEW
            
        // Start location service
        if (locationService != null)
        {
            locationService.StartLocationService();
        }
    }
    
    // ===== PANEL MANAGEMENT =====
    void ShowLoginPanel()
    {
        loginPanel.SetActive(true);
        dashboardPanel.SetActive(false);
        navigationPanel.SetActive(false);
    }
    
    void ShowDashboardPanel()
    {
        loginPanel.SetActive(false);
        dashboardPanel.SetActive(true);
        navigationPanel.SetActive(false);
    }
    
    void ShowNavigationPanel()
    {
        loginPanel.SetActive(false);
        dashboardPanel.SetActive(false);
        navigationPanel.SetActive(true);
    }
    
    // ===== LOGIN =====
    void OnLoginClick()
    {
        string phone = phoneInput.text.Trim();
        string password = passwordInput.text;
        
        if (string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(password))
        {
            statusText.text = "❌ Please enter phone and password";
            return;
        }
        
        loginButton.interactable = false;
        statusText.text = "Logging in...";
        
        StartCoroutine(api.Login(phone, password,
            (response) =>
            {
                driverName = response.user.name;
                welcomeText.text = $"Welcome, {driverName}!";
                statusToggle.isOn = response.user.status == "available";
                
                socketManager.Authenticate(response.user.id);
                
                ShowDashboardPanel();
                LoadPendingRides();
                CheckActiveRide();
                
                // Start periodic location updates
                if (locationService != null)
                {
                    InvokeRepeating("SendLocationUpdate", 5f, 5f);
                }
            },
            (error) =>
            {
                statusText.text = $"❌ Login failed: {error}";
                loginButton.interactable = true;
            }
        ));
    }
    
    void OnLogoutClick()
    {
        CancelInvoke("SendLocationUpdate");
        statusToggle.isOn = false;
        socketManager.UpdateStatus(api.GetDriverId(), "offline");
        ShowLoginPanel();
        ClearRidesList();
        statusText.text = "";
        phoneInput.text = "";
        passwordInput.text = "";
        loginButton.interactable = true;
    }
    
    // ===== STATUS TOGGLE =====
    void OnStatusToggled(bool isAvailable)
    {
        string status = isAvailable ? "available" : "offline";
        socketManager.UpdateStatus(api.GetDriverId(), status);
        
        if (isAvailable)
        {
            LoadPendingRides();
        }
    }
    
    // ===== PENDING RIDES =====
    void OnRefreshClick()
    {
        LoadPendingRides();
    }
    
    void LoadPendingRides()
    {
        Debug.Log("🔄 LoadPendingRides() called");
        
        refreshButton.interactable = false;
        
        float[] coords = locationService != null 
            ? locationService.GetCurrentLocation() 
            : new float[] { 77.8956f, 28.5355f };
        
        Debug.Log($"📍 Using coordinates: {coords[0]}, {coords[1]}");
        
        StartCoroutine(api.GetPendingRides(coords[0], coords[1],
            (response) =>
            {
                Debug.Log("✅ API Response Received!");
                
                if (response == null)
                {
                    Debug.LogError("❌ Response is NULL!");
                    refreshButton.interactable = true;
                    return;
                }
                
                if (response.pendingRides == null)
                {
                    Debug.LogError("❌ response.pendingRides is NULL!");
                    refreshButton.interactable = true;
                    return;
                }
                
                Debug.Log($"✅ Found {response.pendingRides.Count} pending rides");
                
                // Log each ride
                for (int i = 0; i < response.pendingRides.Count; i++)
                {
                    var ride = response.pendingRides[i];
                    Debug.Log($"  Ride {i + 1}: ID={ride._id}, Customer={ride.userId?.name}, Status={ride.status}");
                }
                
                DisplayPendingRides(response.pendingRides);
                refreshButton.interactable = true;
            },
            (error) =>
            {
                Debug.LogError($"❌ API Error: {error}");
                refreshButton.interactable = true;
            }
        ));
    }

    void DisplayPendingRides(List<DriverAPI.PendingRide> rides)
    {
        Debug.Log($"📋 DisplayPendingRides() called with {rides?.Count ?? 0} rides");
        
        // Check if ridesListContent exists
        if (ridesListContent == null)
        {
            Debug.LogError("❌ ridesListContent is NULL! Check Inspector assignment.");
            return;
        }
        
        Debug.Log($"✅ ridesListContent found: {ridesListContent.name}");
        
        // Check if prefab exists
        if (rideItemPrefab == null)
        {
            Debug.LogError("❌ rideItemPrefab is NULL! Assign it in Inspector.");
            return;
        }
        
        Debug.Log($"✅ rideItemPrefab found: {rideItemPrefab.name}");
        
        // Clear existing items
        ClearRidesList();
        Debug.Log("✅ Cleared existing ride items");
        
        if (rides == null || rides.Count == 0)
        {
            Debug.Log("ℹ️ No rides to display - showing empty message");
            
            GameObject emptyItem = Instantiate(rideItemPrefab, ridesListContent);
            Debug.Log($"✅ Created empty item: {emptyItem.name}");
            
            TMP_Text textComponent = emptyItem.GetComponentInChildren<TMP_Text>();
            if (textComponent != null)
            {
                textComponent.text = "No pending rides\n\nWaiting for new requests...";
                Debug.Log("✅ Set empty message text");
            }
            else
            {
                Debug.LogError("❌ No TMP_Text found in prefab!");
            }
            
            Button buttonComponent = emptyItem.GetComponentInChildren<Button>();
            if (buttonComponent != null)
            {
                buttonComponent.gameObject.SetActive(false);
            }
            
            rideItems.Add(emptyItem);
            return;
        }
        
        Debug.Log($"📋 Creating {rides.Count} ride item UI elements...");
        
        for (int i = 0; i < rides.Count; i++)
        {
            var ride = rides[i];
            Debug.Log($"  Creating UI for ride {i + 1}/{rides.Count}: {ride._id}");
            
            GameObject rideItem = Instantiate(rideItemPrefab, ridesListContent);
            Debug.Log($"    ✅ Instantiated: {rideItem.name}");
            
            // Find components
            TMP_Text infoText = rideItem.transform.Find("RideInfoText")?.GetComponent<TMP_Text>();
            if (infoText == null)
            {
                Debug.LogWarning($"    ⚠️ RideInfoText not found in prefab!");
                infoText = rideItem.GetComponentInChildren<TMP_Text>();
                if (infoText != null)
                {
                    Debug.Log($"    ✅ Found TMP_Text via GetComponentInChildren");
                }
            }
            
            Button acceptButton = rideItem.transform.Find("AcceptButton")?.GetComponent<Button>();
            if (acceptButton == null)
            {
                Debug.LogWarning($"    ⚠️ AcceptButton not found by name, searching...");
                acceptButton = rideItem.GetComponentInChildren<Button>();
                if (acceptButton != null)
                {
                    Debug.Log($"    ✅ Found Button via GetComponentInChildren");
                }
            }
            
            // Set ride info
            if (infoText != null)
            {
                string rideInfo = $"Ride #{ride._id.Substring(0, 6)}\n" +
                                 $"Customer: {ride.userId.name}\n" +
                                 $"Phone: {ride.userId.phone}\n" +
                                 $"From: {ride.pickup.coordinates[1]:F4}, {ride.pickup.coordinates[0]:F4}\n" +
                                 $"To: {ride.destination.coordinates[1]:F4}, {ride.destination.coordinates[0]:F4}";
                
                infoText.text = rideInfo;
                Debug.Log($"    ✅ Set ride info text");
            }
            else
            {
                Debug.LogError($"    ❌ Could not find any TMP_Text component!");
            }
            
            // Setup button
            if (acceptButton != null)
            {
                string rideId = ride._id;
                acceptButton.onClick.RemoveAllListeners();
                acceptButton.onClick.AddListener(() => {
                    Debug.Log($"🎯 Accept button clicked for ride {rideId}");
                    OnAcceptRide(rideId, ride);
                });
                Debug.Log($"    ✅ Setup accept button");
            }
            else
            {
                Debug.LogError($"    ❌ Could not find any Button component!");
            }
            
            rideItems.Add(rideItem);
        }
        
        Debug.Log($"✅ Successfully displayed {rideItems.Count} ride items in UI");
        
        // Check if items are visible
        Canvas.ForceUpdateCanvases();
        Debug.Log($"✅ Forced canvas update");
    }

    void ClearRidesList()
    {
        Debug.Log($"🗑️ Clearing {rideItems.Count} existing ride items");
        
        foreach (var item in rideItems)
        {
            if (item != null)
            {
                Destroy(item);
            }
        }
        rideItems.Clear();
        
        Debug.Log("✅ Ride list cleared");
    }
    
    float CalculateDistance(float[] point1, float[] point2)
    {
        // Haversine formula for distance between two coordinates
        float lat1 = point1[1] * Mathf.Deg2Rad;
        float lon1 = point1[0] * Mathf.Deg2Rad;
        float lat2 = point2[1] * Mathf.Deg2Rad;
        float lon2 = point2[0] * Mathf.Deg2Rad;
        
        float dLat = lat2 - lat1;
        float dLon = lon2 - lon1;
        
        float a = Mathf.Sin(dLat / 2) * Mathf.Sin(dLat / 2) +
                  Mathf.Cos(lat1) * Mathf.Cos(lat2) *
                  Mathf.Sin(dLon / 2) * Mathf.Sin(dLon / 2);
        
        float c = 2 * Mathf.Atan2(Mathf.Sqrt(a), Mathf.Sqrt(1 - a));
        
        return 6371 * c; // Earth radius in km
    }
    
    // ===== ACCEPT RIDE =====
void OnAcceptRide(string rideId, DriverAPI.PendingRide ride)
{
    Debug.Log($"🎯 Accepting ride: {rideId}");
    
    StartCoroutine(api.AcceptRide(rideId,
        (response) =>
        {
            Debug.Log("✅ Ride accepted successfully!");
            
            currentRideId = rideId;
            socketManager.JoinRide(rideId);
            
            // Update active ride section
            activeRideDetails.text = $"<color=#2196F3><b>ACTIVE RIDE</b></color>\n\n" +
                                    $"<b>Customer:</b> {ride.userId.name}\n" +
                                    $"<b>Phone:</b> {ride.userId.phone}\n" +
                                    $"<b>Pickup:</b> {ride.pickup.address}\n" +
                                    $"<b>Destination:</b> {ride.destination.address}\n" +
                                    $"<b>Status:</b> <color=#FF9800>Accepted - Go to pickup</color>";
            
            // Enable buttons
            if (startTripButton != null)
            {
                startTripButton.interactable = true;
                Debug.Log("✅ Start Trip button enabled");
            }
            
            if (completeRideButton != null)
            {
                completeRideButton.interactable = false;
                Debug.Log("✅ Complete button disabled");
            }
            
            if (cancelRideButton != null)
            {
                cancelRideButton.interactable = true;
                Debug.Log("✅ Cancel button enabled");
            }
            
            // ✅ NEW: Clear pending rides list immediately
            ClearRidesList();
            Debug.Log("✅ Cleared pending rides list after accepting");
            
            // ✅ NEW: Show message in pending rides area
            GameObject messageItem = Instantiate(rideItemPrefab, ridesListContent);
            TMP_Text messageText = messageItem.GetComponentInChildren<TMP_Text>();
            if (messageText != null)
            {
                messageText.text = "<color=#4CAF50><b>Ride Accepted!</b></color>\n\nYou have an active ride.\nComplete it to see new rides.";
                messageText.alignment = TextAlignmentOptions.Center;
            }
            Button messageButton = messageItem.GetComponentInChildren<Button>();
            if (messageButton != null)
            {
                messageButton.gameObject.SetActive(false);
            }
            rideItems.Add(messageItem);
            
            // Update navigation panel
            customerInfoText.text = $"Customer: {ride.userId.name}\nPhone: {ride.userId.phone}";
            pickupLocationText.text = $"📍 Pickup: {ride.pickup.coordinates[1]:F4}, {ride.pickup.coordinates[0]:F4}";
            destinationText.text = $"🎯 Destination: {ride.destination.coordinates[1]:F4}, {ride.destination.coordinates[0]:F4}";
            
            // Start location tracking
            if (locationService != null)
            {
                locationService.SetActiveRide(rideId);
                Debug.Log("✅ Location tracking started");
            }
        },
        (error) =>
        {
            Debug.LogError($"❌ Failed to accept ride: {error}");
        }
    ));
}
    // ===== START TRIP =====
    void OnStartTripClick()
    {
        if (string.IsNullOrEmpty(currentRideId))
        {
            Debug.LogError("❌ No active ride to start!");
            return;
        }
        
        Debug.Log($"🚀 Starting trip: {currentRideId}");
        
        StartCoroutine(api.StartTrip(currentRideId,
            (response) =>
            {
                Debug.Log("✅ Trip started successfully!");
                
                // Update status display
                string currentText = activeRideDetails.text;
                activeRideDetails.text = currentText.Replace(
                    "<color=#FF9800>Accepted - Go to pickup</color>",
                    "<color=#4CAF50>Trip In Progress</color>"
                );
                
                // Update button states
                startTripButton.interactable = false;
                completeRideButton.interactable = true;
                cancelRideButton.interactable = true;
                
                Debug.Log("✅ Buttons updated - Complete ride now enabled");
            },
            (error) =>
            {
                Debug.LogError($"❌ Failed to start trip: {error}");
            }
        ));
    }
    
    // ===== COMPLETE RIDE =====
void OnCompleteRideClick()
{
    if (string.IsNullOrEmpty(currentRideId))
    {
        Debug.LogError("❌ No active ride to complete!");
        return;
    }
    
    Debug.Log($"✅ Completing ride: {currentRideId}");
    
    StartCoroutine(api.CompleteRide(currentRideId,
        (response) =>
        {
            Debug.Log("✅ Ride completed successfully!");
            
            // Update active ride section
            activeRideDetails.text = "<color=#4CAF50><b>✅ RIDE COMPLETED!</b></color>\n\n" +
                                    "Great job! Loading new rides...";
            
            // Disable all buttons
            startTripButton.interactable = false;
            completeRideButton.interactable = false;
            cancelRideButton.interactable = false;
            
            // Clear active ride
            string completedRideId = currentRideId;
            currentRideId = null;
            
            // Stop location tracking
            if (locationService != null)
            {
                locationService.ClearActiveRide();
            }
            
            // ✅ NEW: Show completion message temporarily
            ClearRidesList();
            GameObject messageItem = Instantiate(rideItemPrefab, ridesListContent);
            TMP_Text messageText = messageItem.GetComponentInChildren<TMP_Text>();
            if (messageText != null)
            {
                messageText.text = "<color=#4CAF50><b>✅ Ride Completed!</b></color>\n\nFetching new rides...";
                messageText.alignment = TextAlignmentOptions.Center;
                messageText.fontSize = 28;
            }
            Button messageButton = messageItem.GetComponentInChildren<Button>();
            if (messageButton != null)
            {
                messageButton.gameObject.SetActive(false);
            }
            rideItems.Add(messageItem);
            
            // ✅ NEW: Reload pending rides immediately (not after delay)
            StartCoroutine(ReloadRidesAfterDelay(1f));
            
            Debug.Log("✅ Ride completion handled, reloading rides");
        },
        (error) =>
        {
            Debug.LogError($"❌ Failed to complete ride: {error}");
        }
    ));
}
    // ===== CANCEL RIDE =====
void OnCancelRideClick()
{
    if (string.IsNullOrEmpty(currentRideId))
    {
        Debug.LogError("❌ No active ride to cancel!");
        return;
    }
    
    Debug.Log($"❌ Cancelling ride: {currentRideId}");
    
    StartCoroutine(api.CancelRide(currentRideId,
        () =>
        {
            Debug.Log("✅ Ride cancelled successfully");
            
            // Update active ride section
            activeRideDetails.text = "<color=#F44336><b>❌ RIDE CANCELLED</b></color>\n\n" +
                                    "Loading new rides...";
            
            // Disable all buttons
            startTripButton.interactable = false;
            completeRideButton.interactable = false;
            cancelRideButton.interactable = false;
            
            // Clear active ride
            currentRideId = null;
            
            // Stop location tracking
            if (locationService != null)
            {
                locationService.ClearActiveRide();
            }
            
            // ✅ NEW: Show cancellation message temporarily
            ClearRidesList();
            GameObject messageItem = Instantiate(rideItemPrefab, ridesListContent);
            TMP_Text messageText = messageItem.GetComponentInChildren<TMP_Text>();
            if (messageText != null)
            {
                messageText.text = "<color=#FF9800>Ride Cancelled</color>\n\nFetching new rides...";
                messageText.alignment = TextAlignmentOptions.Center;
                messageText.fontSize = 28;
            }
            Button messageButton = messageItem.GetComponentInChildren<Button>();
            if (messageButton != null)
            {
                messageButton.gameObject.SetActive(false);
            }
            rideItems.Add(messageItem);
            
            // ✅ NEW: Reload pending rides immediately
            StartCoroutine(ReloadRidesAfterDelay(1f));
            
            Debug.Log("✅ Ride cancellation handled, reloading rides");
        },
        (error) =>
        {
            Debug.LogError($"❌ Failed to cancel ride: {error}");
        }
    ));
}
    // ===== NAVIGATION =====
    void OnNavigationClick()
    {
        // Open device's default maps app
        string pickup = pickupLocationText.text.Replace("📍 Pickup: ", "");
        string[] coords = pickup.Split(',');
        
        if (coords.Length == 2)
        {
            float lat = float.Parse(coords[0].Trim());
            float lon = float.Parse(coords[1].Trim());
            
            Debug.Log($"🗺️ Opening maps for location: {lat}, {lon}");
            
            #if UNITY_ANDROID
            Application.OpenURL($"geo:{lat},{lon}?q={lat},{lon}");
            #elif UNITY_IOS
            Application.OpenURL($"maps://?q={lat},{lon}");
            #else
            Application.OpenURL($"https://www.google.com/maps/search/?api=1&query={lat},{lon}");
            #endif
        }
    }
    
    // ===== LOCATION UPDATES =====
    void SendLocationUpdate()
    {
        // Only update location if there's an active ride
        if (string.IsNullOrEmpty(currentRideId)) return;
        if (locationService == null) return;
        
        float[] coords = locationService.GetCurrentLocation();
        
        StartCoroutine(api.UpdateLocation(coords,
            () =>
            {
                // Also emit through socket for real-time updates
                socketManager.SendLocationUpdate(currentRideId, coords);
                Debug.Log($"📍 Location updated and broadcasted: {coords[1]}, {coords[0]}");
            },
            (error) =>
            {
                Debug.LogError($"❌ Failed to update location: {error}");
            }
        ));
    }
    
    // ===== SOCKET EVENTS =====
    void OnNewRideNotification(DriverSocketManager.NewRideData rideData)
    {
        Debug.Log($"🔔 New ride request received: {rideData._id}");
        
        // Auto-refresh if driver is available
        if (statusToggle != null && statusToggle.isOn)
        {
            LoadPendingRides();
        }
    }
    
    // ===== CHECK ACTIVE RIDE ON LOGIN =====
    void CheckActiveRide()
    {
        Debug.Log("🔍 Checking for active ride on login...");
        
        StartCoroutine(api.GetActiveRide(
            (response) =>
            {
                if (response.ride != null)
                {
                    Debug.Log($"✅ Found active ride: {response.ride._id}");
                    
                    currentRideId = response.ride._id;
                    socketManager.JoinRide(currentRideId);
                    
                    // Display ride info
                    activeRideDetails.text = $"<color=#2196F3><b>ACTIVE RIDE (Restored)</b></color>\n\n" +
                                            $"<b>Customer:</b> {response.ride.userId.name}\n" +
                                            $"<b>Phone:</b> {response.ride.userId.phone}\n" +
                                            $"<b>Pickup:</b> {response.ride.pickup.address}\n" +
                                            $"<b>Destination:</b> {response.ride.destination.address}\n" +
                                            $"<b>Status:</b> {response.ride.status}";
                    
                    // Set button states based on ride status
                    if (response.ride.status == "accepted")
                    {
                        startTripButton.interactable = true;
                        completeRideButton.interactable = false;
                        cancelRideButton.interactable = true;
                        Debug.Log("✅ Ride status: Accepted - Start button enabled");
                    }
                    else if (response.ride.status == "ontrip")
                    {
                        startTripButton.interactable = false;
                        completeRideButton.interactable = true;
                        cancelRideButton.interactable = true;
                        Debug.Log("✅ Ride status: On Trip - Complete button enabled");
                    }
                    
                    // Restart location tracking
                    if (locationService != null)
                    {
                        locationService.SetActiveRide(currentRideId);
                    }
                }
                else
                {
                    Debug.Log("ℹ️ No active ride found");
                }
            },
            (error) =>
            {
                Debug.Log($"ℹ️ No active ride: {error}");
            }
        ));
    }
    IEnumerator ReloadRidesAfterDelay(float delay)
{
    yield return new WaitForSeconds(delay);
    
    Debug.Log("🔄 Auto-reloading pending rides...");
    LoadPendingRides();
}
void OnRideTakenByOther(string takenRideId)
{
    Debug.Log($"🚫 Ride {takenRideId} taken by another driver - removing from list");
    LoadPendingRides();
    // Remove the ride from current display
    for (int i = rideItems.Count - 1; i >= 0; i--)
    {
        GameObject item = rideItems[i];
        if (item != null)
        {
            // Check if this item's button has the taken ride ID
            Button btn = item.GetComponentInChildren<Button>();
            if (btn != null)
            {
                // If the ride was in our list, remove it
                Destroy(item);
                rideItems.RemoveAt(i);
                Debug.Log($"✅ Removed taken ride from display");
            }
        }
    }
    
    // If list is now empty, show message
    if (rideItems.Count == 0)
    {
        GameObject messageItem = Instantiate(rideItemPrefab, ridesListContent);
        TMP_Text messageText = messageItem.GetComponentInChildren<TMP_Text>();
        if (messageText != null)
        {
            messageText.text = "All rides taken!\n\nRefresh to see new rides.";
            messageText.alignment = TextAlignmentOptions.Center;
        }
        Button messageButton = messageItem.GetComponentInChildren<Button>();
        if (messageButton != null)
        {
            messageButton.gameObject.SetActive(false);
        }
        rideItems.Add(messageItem);
    }
}

}