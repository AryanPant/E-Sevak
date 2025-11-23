using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class OptimizedMapController : MonoBehaviour
{
    [Header("MBTiles")]
    public string mbtilesName = "Map.mbtiles";

    [Header("Tile Prefab")]
    public RawImage tilePrefab;

    [Header("Zoom Settings")]
    [Range(16, 21)]
    public int zoom = 19;
    float targetZoom;
    public float zoomSmooth = 0.25f;

    [Header("Movement")]
    public float panSpeed = 0.000015f;
    public float dragToLon = 0.0000015f;  // Increased 10x
    public float dragToLat = 0.0000015f;  // Increased 10x

    [Header("Loading")]
    public int tilesPerFrame = 2;
    public int baseGridRadius = 2;

    [Header("IITR Bounds")]
    public double minLon = 77.888, minLat = 29.864, maxLon = 77.904, maxLat = 29.875;

    // Logical map center
    public double latitude = 29.869;
    public double longitude = 77.896;

    MbTilesReader reader;
    int lastCenterX = int.MinValue;
    int lastCenterY = int.MinValue;
    int gridRadius;

    List<RawImage> tiles = new List<RawImage>();
    List<Texture2D> textures = new List<Texture2D>();
    Queue<(int tx, int ty, int id)> loadQueue = new Queue<(int, int, int)>();

    bool loading = false;

    void Start()
    {
        targetZoom = zoom;
        reader = new MbTilesReader(mbtilesName);

        gridRadius = baseGridRadius;
        BuildTilePool();
        UpdateTiles();
    }

    void Update()
    {
        HandleKeyboard();
        HandleZoom();
        ClampLatLon();
        UpdateTiles();
    }

    // REMOVED: LateUpdate that was disabling raycastTarget
    // This was preventing drag detection!

    void HandleKeyboard()
    {
        if (Input.GetKey(KeyCode.W)) latitude += panSpeed;
        if (Input.GetKey(KeyCode.S)) latitude -= panSpeed;
        if (Input.GetKey(KeyCode.A)) longitude -= panSpeed;
        if (Input.GetKey(KeyCode.D)) longitude += panSpeed;
    }

    void HandleZoom()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (scroll > 0) targetZoom += 1; // FIXED: Scroll up = zoom in
        if (scroll < 0) targetZoom -= 1; // FIXED: Scroll down = zoom out

        targetZoom = Mathf.Clamp(targetZoom, 16, 21);
        
        // Smooth zoom transition
        float currentZoomFloat = Mathf.Lerp(zoom, targetZoom, zoomSmooth);
        int newZoom = Mathf.RoundToInt(currentZoomFloat);

        if (newZoom != zoom)
        {
            zoom = newZoom;
            gridRadius = zoom < 18 ? 2 : 1;

            // Scale the entire map container based on zoom
            float scale = Mathf.Pow(2f, zoom - 19);
            transform.localScale = new Vector3(scale, scale, 1f);

            BuildTilePool();
            lastCenterX = int.MinValue;
            lastCenterY = int.MinValue;
        }
    }

    void ClampLatLon()
    {
        latitude = Mathf.Clamp((float)latitude, (float)minLat, (float)maxLat);
        longitude = Mathf.Clamp((float)longitude, (float)minLon, (float)maxLon);
    }

    void BuildTilePool()
    {
        foreach (Transform c in transform)
            Destroy(c.gameObject);

        tiles.Clear();
        textures.Clear();

        int total = (2 * gridRadius + 1) * (2 * gridRadius + 1);

        for (int i = 0; i < total; i++)
        {
            RawImage t = Instantiate(tilePrefab, transform);
            // FIXED: Keep raycastTarget false on tiles (they don't need events)
            t.raycastTarget = false;
            tiles.Add(t);

            Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            textures.Add(tex);
        }
    }

    void UpdateTiles()
    {
        TileMath.LatLonToTile(latitude, longitude, zoom, out int cx, out int cy);

        if (cx == lastCenterX && cy == lastCenterY)
            return;

        lastCenterX = cx;
        lastCenterY = cy;

        loadQueue.Clear();
        
        // FIXED: Use fixed 256px size, scale the container instead
        float size = 256f;

        int id = 0;
        for (int dx = -gridRadius; dx <= gridRadius; dx++)
        {
            for (int dy = -gridRadius; dy <= gridRadius; dy++)
            {
                int tx = cx + dx;
                int ty = cy + dy;

                RawImage t = tiles[id];

                // Center-based placement
                t.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.pivot = new Vector2(0.5f, 0.5f);

                // FIXED: Keep tiles square at 256x256
                t.rectTransform.sizeDelta = new Vector2(size, size);
                t.rectTransform.anchoredPosition = new Vector2(dx * size, -dy * size);

                t.texture = null;

                loadQueue.Enqueue((tx, ty, id));
                id++;
            }
        }

        if (!loading)
            StartCoroutine(LoadTiles());
    }

    IEnumerator LoadTiles()
    {
        loading = true;

        while (loadQueue.Count > 0)
        {
            int batch = Mathf.Min(tilesPerFrame, loadQueue.Count);

            for (int i = 0; i < batch; i++)
            {
                var job = loadQueue.Dequeue();
                byte[] bytes = reader.GetTileBytes(zoom, job.tx, job.ty);

                if (bytes != null)
                {
                    Texture2D tex = textures[job.id];
                    if (tex.LoadImage(bytes, true))
                        tiles[job.id].texture = tex;
                }
                else
                {
                    tiles[job.id].texture = null;
                }
            }

            yield return null;
        }

        loading = false;
    }
}