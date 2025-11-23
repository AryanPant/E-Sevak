using UnityEngine;
using System;

public static class TileMath
{
    public static void LatLonToTile(double lat, double lon, int zoom, out int x, out int y)
    {
        double latRad = lat * Math.PI / 180.0;
        int n = 1 << zoom;
        double xt = (lon + 180.0) / 360.0 * n;
        double yt = (1.0 - Math.Log(Math.Tan(latRad) + 1.0 / Math.Cos(latRad)) / Math.PI) / 2.0 * n;

        x = (int)Math.Floor(xt);
        y = (int)Math.Floor(yt);
    }

    public static void TileToLatLon(int x, int y, int zoom, out double lat, out double lon)
    {
        double n = Math.PI - 2.0 * Math.PI * y / (1 << zoom);
        lon = x / (double)(1 << zoom) * 360.0 - 180.0;
        lat = 180.0 / Math.PI * Math.Atan(Math.Sinh(n));
    }
}
