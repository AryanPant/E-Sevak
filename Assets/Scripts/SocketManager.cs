using UnityEngine;
using SocketIOClient;
using System;

public class SocketManager : MonoBehaviour
{
    private SocketIOUnity socket;
    private const string SOCKET_URL = "http://localhost:5000";
    
    public event Action<float[]> OnDriverLocationUpdate;
    public event Action<string> OnRideAccepted;
    public event Action OnTripStarted;
    public event Action OnRideCompleted;
    
    void Start()
    {
        socket = new SocketIOUnity(SOCKET_URL);
        
        socket.OnConnected += (sender, e) =>
        {
            Debug.Log("Socket connected!");
        };
        
        socket.On("driverLocationUpdate", (response) =>
        {
            var data = response.GetValue<DriverLocationData>();
            OnDriverLocationUpdate?.Invoke(data.coordinates);
        });
        
        socket.On("rideAccepted", (response) =>
        {
            var data = response.GetValue<RideAcceptedData>();
            OnRideAccepted?.Invoke(data.rideId);
        });
        
        socket.On("tripStarted", (response) =>
        {
            OnTripStarted?.Invoke();
        });
        
        socket.On("rideCompleted", (response) =>
        {
            OnRideCompleted?.Invoke();
        });
        
        socket.Connect();
    }
    
    public void JoinRide(string rideId)
    {
        socket.Emit("joinRide", rideId);
    }
    
    public void Authenticate(string userId)
    {
        socket.Emit("authenticate", userId);
    }
    
    void OnDestroy()
    {
        socket?.Disconnect();
    }
    
    [System.Serializable]
    public class DriverLocationData
    {
        public float[] coordinates; // [lon, lat]
        public long timestamp;
    }
    
    [System.Serializable]
    public class RideAcceptedData
    {
        public string rideId;
    }
}