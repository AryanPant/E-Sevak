using UnityEngine;
using SocketIOClient;
using System;

public class DriverSocketManager : MonoBehaviour
{
    private SocketIOUnity socket;
    private const string SOCKET_URL = "http://localhost:5000";
    
    public event Action<NewRideData> OnNewRideRequest;
    public event Action<string> OnRideTaken; // ✅ NEW
    
    void Start()
    {
        socket = new SocketIOUnity(SOCKET_URL);
        
        socket.OnConnected += (sender, e) =>
        {
            Debug.Log("Driver socket connected!");
        };
        
        socket.On("newRideRequest", (response) =>
        {
            var data = response.GetValue<NewRideData>();
            OnNewRideRequest?.Invoke(data);
        });
        
        // ✅ NEW: Listen for rides being taken by other drivers
        socket.On("rideTaken", (response) =>
        {
            var data = response.GetValue<RideTakenData>();
            Debug.Log($"🚫 Ride {data.rideId} was taken by another driver");
            OnRideTaken?.Invoke(data.rideId);
        });
        
        socket.Connect();
    }
    
    public void Authenticate(string driverId)
    {
        socket.Emit("authenticate", driverId);
    }
    
    public void UpdateStatus(string userId, string status)
    {
        socket.Emit("updateStatus", new { userId, status });
    }
    
    public void SendLocationUpdate(string rideId, float[] coordinates)
    {
        socket.Emit("driverLocationUpdate", new { rideId, coordinates });
    }
    
    public void JoinRide(string rideId)
    {
        socket.Emit("joinRide", rideId);
    }
    
    void OnDestroy()
    {
        socket?.Disconnect();
    }
    
    [System.Serializable]
    public class NewRideData
    {
        public string _id;
        public LocationData pickup;
        public LocationData destination;
    }
    
    [System.Serializable]
    public class LocationData
    {
        public float[] coordinates;
        public string address;
    }
    
    // ✅ NEW
    [System.Serializable]
    public class RideTakenData
    {
        public string rideId;
    }
}