using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject ridePanel;
    public GameObject trackingPanel;
    
    [Header("Login Panel")]
    public TMP_InputField phoneInput;
    public TMP_InputField passwordInput;
    public Button loginButton;
    public TMP_Text statusText;
    
    [Header("Ride Panel")]
    public TMP_InputField pickupInput;
    public TMP_InputField destinationInput;
    public Button requestRideButton;
    public Button cancelRideButton;
    public TMP_Text rideStatusText;
    
    [Header("Tracking")]
    public TMP_Text driverLocationText;
    public GameObject driverMarker;
    
    private ErickshawAPI api;
    private SocketManager socketManager;
    private string currentRideId;
    
    void Start()
    {
        api = GetComponent<ErickshawAPI>();
        socketManager = GetComponent<SocketManager>();
        
        // Button listeners
        loginButton.onClick.AddListener(OnLoginClick);
        requestRideButton.onClick.AddListener(OnRequestRideClick);
        cancelRideButton.onClick.AddListener(OnCancelRideClick);
        
        // Initial state
        ShowLoginPanel();
        // requestRideButton.interactable = false;
        cancelRideButton.interactable = false;
        
        // Socket events
        socketManager.OnDriverLocationUpdate += OnDriverLocationUpdated;
        socketManager.OnRideAccepted += OnRideAccepted;
        socketManager.OnTripStarted += OnTripStarted;
        socketManager.OnRideCompleted += OnRideCompleted;
    }
    
    // Panel Management
    void ShowLoginPanel()
    {
        loginPanel.SetActive(true);
        ridePanel.SetActive(false);
        trackingPanel.SetActive(false);
    }
    
    void ShowRidePanel()
    {
        loginPanel.SetActive(false);
        ridePanel.SetActive(true);
        trackingPanel.SetActive(false);
    }
    
    void ShowTrackingPanel()
    {
        loginPanel.SetActive(false);
        ridePanel.SetActive(false);
        trackingPanel.SetActive(true);
    }
    
    void OnLoginClick()
    {
        StartCoroutine(api.Login(
            phoneInput.text,
            passwordInput.text,
            (response) =>
            {
                statusText.text = $" Welcome, {response.user.name}!";
                ShowRidePanel();
                socketManager.Authenticate(response.user.id);
            },
            (error) =>
            {
                statusText.text = $"Login failed: {error}";
            }
        ));
    }
    
    void OnRequestRideClick()
    {
        float[] pickup = ParseCoordinates(pickupInput.text);
        float[] dest = ParseCoordinates(destinationInput.text);
        Debug.Log($"Parsed Pickup: {pickup}, Destination: {dest}");
        if (pickup == null || dest == null)
        {
            rideStatusText.text = "Invalid coordinates format";
            return;
        }
        
        StartCoroutine(api.RequestRide(pickup, dest,
            (response) =>
            {
                Debug.Log("Ride requested successfully");
                currentRideId = response.ride._id;
                rideStatusText.text = $"Ride requested! {response.nearbyDriversCount} drivers nearby";
                socketManager.JoinRide(currentRideId);
                ShowTrackingPanel();
                cancelRideButton.interactable = true;
            },
            (error) =>
            {
                rideStatusText.text = $" Error: {error}";
            }
        ));
    }
    
    void OnCancelRideClick()
    {
        StartCoroutine(api.CancelRide(currentRideId,
            () =>
            {
                driverLocationText.text = "❌ Ride cancelled";
                Invoke("ShowRidePanel", 2f);
            },
            (error) =>
            {
                driverLocationText.text = $"❌ Cancel failed: {error}";
            }
        ));
    }
    
    void OnDriverLocationUpdated(float[] coordinates)
    {
        driverLocationText.text = $"🚗 Driver at:\nLat: {coordinates[1]:F4}\nLon: {coordinates[0]:F4}";
        
        if (driverMarker != null)
        {
            driverMarker.transform.position = new Vector3(coordinates[0], 0, coordinates[1]);
        }
    }
    
    void OnRideAccepted(string rideId)
    {
        driverLocationText.text = "✅ Driver accepted your ride!\n\nWaiting for location...";
    }
    
    void OnTripStarted()
    {
        driverLocationText.text = "🚀 Trip started!\n\nTracking driver...";
    }
    
    void OnRideCompleted()
    {
        driverLocationText.text = "✅ Ride completed!\n\nThank you for riding!";
        Invoke("ShowRidePanel", 3f);
    }
    
    float[] ParseCoordinates(string input)
    {
        try
        {
            string[] parts = input.Split(',');
            if (parts.Length != 2) return null;
            return new float[] { float.Parse(parts[0].Trim()), float.Parse(parts[1].Trim()) };
        }
        catch
        {
            return null;
        }
    }
}