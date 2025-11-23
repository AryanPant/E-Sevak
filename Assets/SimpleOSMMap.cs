using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;
using System.IO;
using System.Collections.Generic;

public class SimpleOSMMap : MonoBehaviour
{
    public int zoom = 15;
    public double centerLat = 28.7041;  // Example: Delhi
    public double centerLon = 77.1025;
    public int tileRange = 1; // 1 → 3x3 grid (center + surrounding tiles)
    public float tileSize = 256f;
    public GameObject tilePrefab; // Quad or SpriteRenderer prefab for each tile

    private Dictionary<string, GameObject> activeTiles = new();

    void Start()
    {
        StartCoroutine(UpdateMap());
    }

    IEnumerator UpdateMap()
    {
        int centerX = LonToTileX(centerLon, zoom);
        int centerY = LatToTileY(centerLat, zoom);

        for (int dx = -tileRange; dx <= tileRange; dx++)
        {
            for (int dy = -tileRange; dy <= tileRange; dy++)
            {
                int x = centerX + dx;
                int y = centerY + dy;
                string tileKey = $"{zoom}/{x}/{y}";

                if (activeTiles.ContainsKey(tileKey)) continue;

                Vector3 pos = new Vector3(dx * tileSize, -dy * tileSize, 0);
                GameObject tile = Instantiate(tilePrefab, pos, Quaternion.identity, transform);
                activeTiles[tileKey] = tile;

                yield return StartCoroutine(LoadTile(tile, x, y, zoom));
            }
        }
    }

    IEnumerator LoadTile(GameObject tile, int x, int y, int z)
    {
        string path = Path.Combine(Application.persistentDataPath, $"{z}_{x}_{y}.png");
        Texture2D tex = new Texture2D(2, 2);

        if (File.Exists(path))
        {
            tex.LoadImage(File.ReadAllBytes(path));
        }
        else
        {
            string url = $"https://tile.openstreetmap.org/{z}/{x}/{y}.png";
            using (UnityWebRequest www = UnityWebRequestTexture.GetTexture(url))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityWebRequest.Result.Success)
                {
                    tex = ((DownloadHandlerTexture)www.downloadHandler).texture;
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                }
                else
                {
                    Debug.LogError("Tile download failed: " + www.error);
                }
            }
        }

        tile.GetComponent<Renderer>().material.mainTexture = tex;
    }

    public void Reload()
    {
        foreach (var t in activeTiles.Values)
            Destroy(t);
        activeTiles.Clear();
        StopAllCoroutines();
        StartCoroutine(UpdateMap());
    }

    // Coordinate conversion
    int LonToTileX(double lon, int z) => (int)((lon + 180.0) / 360.0 * (1 << z));
    int LatToTileY(double lat, int z)
    {
        double rad = lat * Math.PI / 180.0;
        return (int)((1.0 - Math.Log(Math.Tan(rad) + 1.0 / Math.Cos(rad)) / Math.PI) / 2.0 * (1 << z));
    }
}
