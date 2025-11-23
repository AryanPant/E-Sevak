using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class ErickshawAPI : MonoBehaviour
{
    private const string BASE_URL = "http://localhost:5000/api";
    private string authToken = "";
    
    [System.Serializable]
    public class LoginResponse
    {
        public string token;
        public User user;
    }
    
    [System.Serializable]
    public class User
    {
        public string id;
        public string name;
        public string role;
    }
    
    [System.Serializable]
    public class RideRequest
    {
        public Location pickup;
        public Location destination;
    }
    
    [System.Serializable]
    public class Location
    {
        public float[] coordinates; // [lon, lat]
        public string address;
    }
    
    [System.Serializable]
    public class RideResponse
    {
        public Ride ride;
        public int nearbyDriversCount;
    }
    
    [System.Serializable]
    public class Ride
    {
        public string _id;
        public string status;
        public Location pickup;
        public Location destination;
    }

    // Login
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
                authToken = response.token;
                onSuccess?.Invoke(response);
            }
            else
            {
                onError?.Invoke(request.error);
            }
        }
    }
    
    // Request Ride
    public IEnumerator RequestRide(float[] pickupCoords, float[] destCoords, Action<RideResponse> onSuccess, Action<string> onError)
    {
        var rideRequest = new RideRequest
        {
            pickup = new Location { coordinates = pickupCoords, address = "Pickup" },
            destination = new Location { coordinates = destCoords, address = "Destination" }
        };
        
        string json = JsonConvert.SerializeObject(rideRequest);
        
        using (UnityWebRequest request = UnityWebRequest.Post($"{BASE_URL}/rides/request", json, "application/json"))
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
}