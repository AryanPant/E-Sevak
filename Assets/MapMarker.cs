using UnityEngine;
using System;

public class MapMarker : MonoBehaviour
{
    public GameObject markerPrefab;
    public OSMMapManager mapManager;

    public GameObject AddMarker(double lat, double lon)
    {
        GameObject m = Instantiate(markerPrefab, mapManager.transform);
        m.name = "marker";
        Vector2 local = LatLonToLocal(lat, lon);
        m.transform.localPosition = new Vector3(local.x, local.y, -0.1f);
        return m;
    }

    Vector2 LatLonToLocal(double lat, double lon)
    {
        double dLat = (lat - mapManager.centerLat) * 110540.0;
        double dLon = (lon - mapManager.centerLon) * 111320.0 * Math.Cos(lat * Math.PI / 180.0);

        float x = (float)(dLon / 256.0 * mapManager.tileSize);
        float y = (float)(-dLat / 256.0 * mapManager.tileSize);
        return new Vector2(x, y);
    }
}
