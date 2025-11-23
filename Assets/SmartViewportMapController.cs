using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SmartViewportMapController : MonoBehaviour
{
    [Header("MBTiles")]
    public string mbtilesName = "Map.mbtiles";

    [Header("Display")]
    public RawImage mapDisplay;
    public int textureSize = 2048; // Size of the render texture (viewport)

    [Header("Zoom Settings")]
    [Range(16, 21)]
    public int zoom = 19;
    public float zoomSmooth = 0.2f;
    float targetZoom;

    [Header("Movement")]
    public float dragToLon = 0.0002f;
    public float dragToLat = 0.0002f;
    public float keyboardSpeed = 0.00002f;

    [Header("IITR Bounds")]
    public double minLon = 77.888, minLat = 29.864, maxLon = 77.904, maxLat = 29.875;

    [Header("Rendering")]
    public int tilesPerFrame = 4;
    public int renderDistance = 3; // How many tiles to load around visible area

    // Current position
    public double latitude = 29.869;
    public double longitude = 77.896;

    // Internal
    MbTilesReader reader;
    RenderTexture renderTexture;
    
    // Tile cache: stores loaded tiles
    Dictionary<string, Texture2D> tileCache = new Dictionary<string, Texture2D>();
    Queue<TileRequest> loadQueue = new Queue<TileRequest>();
    
    // Visible tile tracking
    int lastCenterX = int.MinValue;
    int lastCenterY = int.MinValue;
    int lastZoom = -1;
    
    bool loading = false;
    
    struct TileRequest
    {
        public int zoom;
        public int x;
        public int y;
        public Vector2 position; // Position in render texture
    }

    void Start()
    {
        targetZoom = zoom;
        reader = new MbTilesReader(mbtilesName);
        
        // Create render texture
        renderTexture = new RenderTexture(textureSize, textureSize, 0, RenderTextureFormat.ARGB32);
        renderTexture.filterMode = FilterMode.Bilinear;
        
        if (mapDisplay == null)
            mapDisplay = GetComponent<RawImage>();
            
        mapDisplay.texture = renderTexture;
        
        UpdateVisibleTiles();
    }

    void Update()
    {
        HandleKeyboard();
        HandleZoom();
        ClampLatLon();
        
        // Check if we need to update tiles
        TileMath.LatLonToTile(latitude, longitude, zoom, out int cx, out int cy);
        if (cx != lastCenterX || cy != lastCenterY || zoom != lastZoom)
        {
            UpdateVisibleTiles();
        }
    }

    void HandleKeyboard()
    {
        if (Input.GetKey(KeyCode.W)) latitude += keyboardSpeed;
        if (Input.GetKey(KeyCode.S)) latitude -= keyboardSpeed;
        if (Input.GetKey(KeyCode.A)) longitude -= keyboardSpeed;
        if (Input.GetKey(KeyCode.D)) longitude += keyboardSpeed;
    }

    void HandleZoom()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (scroll > 0) targetZoom += 1;
        if (scroll < 0) targetZoom -= 1;

        targetZoom = Mathf.Clamp(targetZoom, 16, 21);
        
        float currentZoomFloat = Mathf.Lerp(zoom, targetZoom, zoomSmooth);
        int newZoom = Mathf.RoundToInt(currentZoomFloat);

        if (newZoom != zoom)
        {
            zoom = newZoom;
            lastZoom = zoom;
            ClearOldTiles(); // Clear cache when zoom changes
        }
    }

    void ClampLatLon()
    {
        latitude = Mathf.Clamp((float)latitude, (float)minLat, (float)maxLat);
        longitude = Mathf.Clamp((float)longitude, (float)minLon, (float)maxLon);
    }

    void UpdateVisibleTiles()
    {
        TileMath.LatLonToTile(latitude, longitude, zoom, out int cx, out int cy);
        
        lastCenterX = cx;
        lastCenterY = cy;
        lastZoom = zoom;
        
        loadQueue.Clear();
        
        // Calculate how many tiles fit in viewport
        int tilesHorizontal = Mathf.CeilToInt(textureSize / 256f);
        int tilesVertical = Mathf.CeilToInt(textureSize / 256f);
        
        int radius = Mathf.Max(tilesHorizontal, tilesVertical) / 2 + renderDistance;
        
        // Queue tiles for loading
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                int tx = cx + dx;
                int ty = cy + dy;
                
                TileRequest req = new TileRequest
                {
                    zoom = zoom,
                    x = tx,
                    y = ty,
                    position = new Vector2(dx * 256, -dy * 256)
                };
                
                loadQueue.Enqueue(req);
            }
        }
        
        if (!loading)
            StartCoroutine(LoadAndRenderTiles());
    }

    IEnumerator LoadAndRenderTiles()
    {
        loading = true;
        
        // Clear render texture
        RenderTexture.active = renderTexture;
        GL.Clear(true, true, new Color(0.9f, 0.9f, 0.85f)); // Light background color
        RenderTexture.active = null;
        
        while (loadQueue.Count > 0)
        {
            int batch = Mathf.Min(tilesPerFrame, loadQueue.Count);
            
            for (int i = 0; i < batch; i++)
            {
                TileRequest req = loadQueue.Dequeue();
                string key = $"{req.zoom}_{req.x}_{req.y}";
                
                Texture2D tile = null;
                
                // Check cache first
                if (tileCache.ContainsKey(key))
                {
                    tile = tileCache[key];
                }
                else
                {
                    // Load from MBTiles
                    byte[] bytes = reader.GetTileBytes(req.zoom, req.x, req.y);
                    if (bytes != null)
                    {
                        tile = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                        tile.wrapMode = TextureWrapMode.Clamp;
                        
                        if (tile.LoadImage(bytes, true))
                        {
                            // Add to cache
                            tileCache[key] = tile;
                        }
                    }
                }
                
                // Render tile to texture at correct position
                if (tile != null)
                {
                    BlitTileToRenderTexture(tile, req.position);
                }
            }
            
            yield return null;
        }
        
        loading = false;
    }

    void BlitTileToRenderTexture(Texture2D tile, Vector2 position)
    {
        // Calculate position in render texture (centered)
        int centerX = textureSize / 2;
        int centerY = textureSize / 2;
        
        int x = centerX + (int)position.x;
        int y = centerY + (int)position.y;
        
        // Only draw if within bounds
        if (x >= -256 && x < textureSize && y >= -256 && y < textureSize)
        {
            RenderTexture.active = renderTexture;
            Graphics.CopyTexture(tile, 0, 0, 0, 0, 256, 256, 
                               renderTexture, 0, 0, x, y);
            RenderTexture.active = null;
        }
    }

    void ClearOldTiles()
    {
        // Keep only tiles from current zoom level
        List<string> keysToRemove = new List<string>();
        
        foreach (var key in tileCache.Keys)
        {
            if (!key.StartsWith($"{zoom}_"))
            {
                keysToRemove.Add(key);
            }
        }
        
        foreach (var key in keysToRemove)
        {
            if (tileCache[key] != null)
                Destroy(tileCache[key]);
            tileCache.Remove(key);
        }
        
        // If cache is too large, remove oldest tiles
        if (tileCache.Count > 100)
        {
            var iterator = tileCache.GetEnumerator();
            for (int i = 0; i < 50 && iterator.MoveNext(); i++)
            {
                Destroy(iterator.Current.Value);
            }
            tileCache.Clear();
        }
    }

    public void UpdatePosition(double deltaLat, double deltaLon)
    {
        latitude += deltaLat;
        longitude += deltaLon;
        ClampLatLon();
    }

    void OnDestroy()
    {
        if (renderTexture != null)
            renderTexture.Release();
            
        foreach (var tile in tileCache.Values)
        {
            if (tile != null)
                Destroy(tile);
        }
        tileCache.Clear();
    }
}