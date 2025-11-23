using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class TileEngine : MonoBehaviour
{
    [Header("MBTiles")]
    public string mbtilesName = "Map.mbtiles";

    [Header("Tile Prefab (RawImage)")]
    public RawImage tilePrefab;

    [Header("Zoom")]
    [Range(16, 21)]
    public int zoom = 19;
    public float zoomSmooth = 0.15f;

    [Header("Grid Configuration")]
    [Tooltip("Grid extends this many tiles beyond viewport")]
    [Range(3, 10)]
    public int gridRadius = 6;
    
    public int tilesPerFrame = 5;

    [Header("Bounds (IITR)")]
    public double minLon = 77.888, minLat = 29.864, maxLon = 77.904, maxLat = 29.875;

    public double latitude = 29.869;
    public double longitude = 77.896;

    private MbTilesReader reader;
    private Dictionary<Vector2Int, TileObject> activeTiles = new Dictionary<Vector2Int, TileObject>();
    private Queue<TileLoadJob> loadQueue = new Queue<TileLoadJob>();
    private Stack<TileObject> tileObjectPool = new Stack<TileObject>();
    private bool loaderRunning = false;

    private int lastCenterTileX = int.MinValue;
    private int lastCenterTileY = int.MinValue;
    private float baseTileSize = 256f;

    private RectTransform rt;

    private struct TileLoadJob
    {
        public int tx, ty, zoom;
        public TileObject tileObj;
    }

    private class TileObject
    {
        public RawImage rawImage;
        public Texture2D texture;
        public Vector2Int tileCoord;
        public bool isActive;
    }

    void Awake()
    {
        rt = GetComponent<RectTransform>();
    }

    void Start()
    {
        reader = new MbTilesReader(mbtilesName);
        InitializeTilePool();
        
        TileMath.LatLonToTile(latitude, longitude, zoom, out lastCenterTileX, out lastCenterTileY);
        SpawnInitialGrid();
    }

    public void UpdateMapCenter(double lat, double lon)
    {
        latitude = Mathf.Clamp((float)lat, (float)minLat, (float)maxLat);
        longitude = Mathf.Clamp((float)lon, (float)minLon, (float)maxLon);
    }

    public void SetZoom(int newZoom)
    {
        if (newZoom != zoom)
        {
            zoom = Mathf.Clamp(newZoom, 16, 21);
            ClearAllTiles();
            TileMath.LatLonToTile(latitude, longitude, zoom, out lastCenterTileX, out lastCenterTileY);
            SpawnInitialGrid();
        }
    }

    void Update()
    {
        // Only move the container - nothing else
        UpdateContainerPosition();
        CheckTileBoundaries();
    }

    void LateUpdate()
    {
        foreach (var kvp in activeTiles)
        {
            if (kvp.Value.rawImage != null)
                kvp.Value.rawImage.raycastTarget = false;
        }
    }

    private void UpdateContainerPosition()
    {
        // Calculate tile position
        double n = 1 << zoom;
        double xt = (longitude + 180.0) / 360.0 * n;
        double latRad = latitude * Mathf.Deg2Rad;
        double yt = (1.0 - Mathf.Log(Mathf.Tan((float)latRad) + 1.0f / Mathf.Cos((float)latRad)) / Mathf.PI) / 2.0 * n;

        int currentTileX = (int)Mathf.Floor((float)xt);
        int currentTileY = (int)Mathf.Floor((float)yt);

        double fracX = xt - currentTileX;
        double fracY = yt - currentTileY;

        float tileScale = Mathf.Pow(2, zoom - 19);
        float tileSize = baseTileSize * tileScale;

        // Calculate offset: how far are we from the reference point (lastCenterTileX/Y)?
        // The container position moves opposite to map movement
        float offsetX = -(currentTileX - lastCenterTileX) * tileSize - (float)(fracX * tileSize);
        float offsetY = (currentTileY - lastCenterTileY) * tileSize + (float)(fracY * tileSize);

        rt.anchoredPosition = new Vector2(offsetX, offsetY);
    }

    private void CheckTileBoundaries()
    {
        int currentCenterX, currentCenterY;
        TileMath.LatLonToTile(latitude, longitude, zoom, out currentCenterX, out currentCenterY);

        if (currentCenterX != lastCenterTileX || currentCenterY != lastCenterTileY)
        {
            UpdateGrid(currentCenterX, currentCenterY);
            lastCenterTileX = currentCenterX;
            lastCenterTileY = currentCenterY;
        }
    }

    private void SpawnInitialGrid()
    {
        int maxTile = (1 << zoom) - 1;
        float tileScale = Mathf.Pow(2, zoom - 19);
        float tileSize = baseTileSize * tileScale;

        for (int dy = -gridRadius; dy <= gridRadius; dy++)
        {
            for (int dx = -gridRadius; dx <= gridRadius; dx++)
            {
                int tx = lastCenterTileX + dx;
                int ty = lastCenterTileY + dy;

                if (tx < 0 || tx > maxTile || ty < 0 || ty > maxTile)
                    continue;

                Vector2Int tileCoord = new Vector2Int(tx, ty);
                SpawnTileAtCoordinate(tileCoord, dx, dy, tileSize);
            }
        }
    }

    private void UpdateGrid(int newCenterX, int newCenterY)
    {
        int maxTile = (1 << zoom) - 1;
        float tileScale = Mathf.Pow(2, zoom - 19);
        float tileSize = baseTileSize * tileScale;

        // Remove tiles outside grid
        List<Vector2Int> tilesToRemove = new List<Vector2Int>();
        foreach (var kvp in activeTiles)
        {
            int dx = kvp.Key.x - newCenterX;
            int dy = kvp.Key.y - newCenterY;
            
            if (Mathf.Abs(dx) > gridRadius || Mathf.Abs(dy) > gridRadius)
            {
                tilesToRemove.Add(kvp.Key);
            }
        }
        
        foreach (var coord in tilesToRemove)
        {
            DestroyTile(coord);
        }

        // Add missing tiles in grid
        for (int dy = -gridRadius; dy <= gridRadius; dy++)
        {
            for (int dx = -gridRadius; dx <= gridRadius; dx++)
            {
                int tx = newCenterX + dx;
                int ty = newCenterY + dy;

                if (tx < 0 || tx > maxTile || ty < 0 || ty > maxTile)
                    continue;

                Vector2Int tileCoord = new Vector2Int(tx, ty);
                
                if (!activeTiles.ContainsKey(tileCoord))
                {
                    // Calculate position relative to original reference (lastCenterTileX/Y from Start)
                    int relX = tx - lastCenterTileX;
                    int relY = ty - lastCenterTileY;
                    SpawnTileAtCoordinate(tileCoord, relX, relY, tileSize);
                }
            }
        }
    }

    private void SpawnTileAtCoordinate(Vector2Int tileCoord, int gridX, int gridY, float tileSize)
    {
        TileObject tileObj = GetTileFromPool();
        tileObj.tileCoord = tileCoord;
        tileObj.isActive = true;
        
        // Set ABSOLUTE position based on grid coordinate - NEVER CHANGES after this
        tileObj.rawImage.rectTransform.sizeDelta = new Vector2(tileSize, tileSize);
        tileObj.rawImage.rectTransform.anchoredPosition = new Vector2(gridX * tileSize, -gridY * tileSize);
        
        activeTiles[tileCoord] = tileObj;
        
        loadQueue.Enqueue(new TileLoadJob
        {
            tx = tileCoord.x,
            ty = tileCoord.y,
            zoom = zoom,
            tileObj = tileObj
        });
        
        if (!loaderRunning && loadQueue.Count > 0)
            StartCoroutine(TileLoadCoroutine());
    }

    private void DestroyTile(Vector2Int tileCoord)
    {
        if (activeTiles.TryGetValue(tileCoord, out TileObject tileObj))
        {
            ReturnTileToPool(tileObj);
            activeTiles.Remove(tileCoord);
        }
    }

    private void InitializeTilePool()
    {
        int initialPoolSize = 20;
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateNewTileObject();
        }
    }

    private TileObject GetTileFromPool()
    {
        if (tileObjectPool.Count > 0)
        {
            TileObject tile = tileObjectPool.Pop();
            tile.rawImage.gameObject.SetActive(true);
            return tile;
        }
        return CreateNewTileObject();
    }

    private TileObject CreateNewTileObject()
    {
        RawImage rawImg = Instantiate(tilePrefab, transform);
        rawImg.rectTransform.anchorMin = rawImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rawImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rawImg.raycastTarget = false;

        Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        return new TileObject
        {
            rawImage = rawImg,
            texture = tex,
            isActive = true
        };
    }

    private void ReturnTileToPool(TileObject tileObj)
    {
        tileObj.isActive = false;
        tileObj.rawImage.texture = null;
        tileObj.rawImage.gameObject.SetActive(false);
        tileObjectPool.Push(tileObj);
    }

    private void ClearAllTiles()
    {
        foreach (var kvp in activeTiles)
        {
            ReturnTileToPool(kvp.Value);
        }
        activeTiles.Clear();
        loadQueue.Clear();
    }

    IEnumerator TileLoadCoroutine()
    {
        loaderRunning = true;

        while (loadQueue.Count > 0)
        {
            int batch = Mathf.Min(tilesPerFrame, loadQueue.Count);
            for (int i = 0; i < batch; i++)
            {
                var job = loadQueue.Dequeue();
                byte[] tileData = reader.GetTileBytes(job.zoom, job.tx, job.ty);

                if (tileData != null && tileData.Length > 0 && job.tileObj.isActive)
                {
                    bool loaded = job.tileObj.texture.LoadImage(tileData, true);
                    if (loaded)
                    {
                        job.tileObj.rawImage.texture = job.tileObj.texture;
                    }
                }
            }
            yield return null;
        }

        loaderRunning = false;
    }

    void OnDestroy()
    {
        foreach (var kvp in activeTiles)
        {
            if (kvp.Value.texture != null)
                Destroy(kvp.Value.texture);
        }

        foreach (var tileObj in tileObjectPool)
        {
            if (tileObj.texture != null)
                Destroy(tileObj.texture);
        }
    }
}   