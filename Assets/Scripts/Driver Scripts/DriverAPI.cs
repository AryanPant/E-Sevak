using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class DriverAPI : MonoBehaviour
{
    private const string BASE_URL = "http://localhost:5000/api";
    private string authToken = "";
    private string driverId = "";
    
    [System.Serializable]
    public class LoginResponse
    {
        public string token;
        public DriverUser user;
    }
    
    [System.Serializable]
    public class DriverUser
    {
        public string id;
        public string name;
        public string role;
        public string status;
    }
    
    [System.Serializable]
    public class PendingRidesResponse
    {
        public List<PendingRide> pendingRides;
    }
    
    [System.Serializable]
    public class PendingRide
    {
        public string _id;
        public string status;
        public LocationData pickup;
        public LocationData destination;
        public UserData userId;
        public string createdAt;
    }
    
    [System.Serializable]
    public class LocationData
    {
        public float[] coordinates; // [lon, lat]
        public string address;
    }
    
    [System.Serializable]
    public class UserData
    {
        public string name;
        public string phone;
    }
    
    [System.Serializable]
    public class RideResponse
    {
        public string message;
        public PendingRide ride;
    }
    
    [System.Serializable]
    public class ActiveRideResponse
    {
        public PendingRide ride;
    }
    
    // Login as Driver
    public IEnumerator Login(string phone, string password, Action<LoginResponse> onSuccess, Action<string> onError)
    {
        var loginData = new { phone, password };
        string json = JsonConvert.SerializeObject(loginData);
        
        using (UnityWebRequest request = UnityWebRequest.Post($"{BASE_URL}/auth/login", json, "application/json"))
        {
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                LoginResponse response = JsonConvert.DeserializeObject<LoginResponse>(request.downloadHandler.text);
                
                if (response.user.role != "driver")
                {
                    onError?.Invoke("This account is not a driver account");
                    yield break;
                }
                
                authToken = response.token;
                driverId = response.user.id;
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Get Pending Rides (with location filter)
    public IEnumerator GetPendingRides(float lon, float lat, Action<PendingRidesResponse> onSuccess, Action<string> onError)
    {
        string url = $"{BASE_URL}/rides/pending?lon={lon}&lat={lat}&maxDistance=1000000";
        
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                PendingRidesResponse response = JsonConvert.DeserializeObject<PendingRidesResponse>(request.downloadHandler.text);
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Accept Ride
    public IEnumerator AcceptRide(string rideId, Action<RideResponse> onSuccess, Action<string> onError)
    {
        using (UnityWebRequest request = UnityWebRequest.PostWwwForm($"{BASE_URL}/rides/accept/{rideId}", ""))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                RideResponse response = JsonConvert.DeserializeObject<RideResponse>(request.downloadHandler.text);
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Start Trip
    public IEnumerator StartTrip(string rideId, Action<RideResponse> onSuccess, Action<string> onError)
    {
        using (UnityWebRequest request = UnityWebRequest.PostWwwForm($"{BASE_URL}/rides/start/{rideId}", ""))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                RideResponse response = JsonConvert.DeserializeObject<RideResponse>(request.downloadHandler.text);
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Complete Ride
    public IEnumerator CompleteRide(string rideId, Action<RideResponse> onSuccess, Action<string> onError)
    {
        using (UnityWebRequest request = UnityWebRequest.PostWwwForm($"{BASE_URL}/rides/complete/{rideId}", ""))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                RideResponse response = JsonConvert.DeserializeObject<RideResponse>(request.downloadHandler.text);
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Cancel Ride
    public IEnumerator CancelRide(string rideId, Action onSuccess, Action<string> onError)
    {
        using (UnityWebRequest request = UnityWebRequest.PostWwwForm($"{BASE_URL}/rides/cancel/{rideId}", ""))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Update Driver Location
    public IEnumerator UpdateLocation(float[] coordinates, Action onSuccess, Action<string> onError)
    {
        var locationData = new { coordinates };
        string json = JsonConvert.SerializeObject(locationData);
        
        using (UnityWebRequest request = UnityWebRequest.Post($"{BASE_URL}/rides/location", json, "application/json"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Get Active Ride
    public IEnumerator GetActiveRide(Action<ActiveRideResponse> onSuccess, Action<string> onError)
    {
        using (UnityWebRequest request = UnityWebRequest.Get($"{BASE_URL}/rides/active"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {authToken}");
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                ActiveRideResponse response = JsonConvert.DeserializeObject<ActiveRideResponse>(request.downloadHandler.text);
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    public string GetDriverId() => driverId;
}