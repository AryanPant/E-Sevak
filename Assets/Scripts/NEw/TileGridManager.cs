using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TileGridManager : MonoBehaviour
{
    public RectTransform mapContainer;
    public GameObject tilePrefab;

    public int tileSize = 256;
    public int gridSize = 9;

    public int zoom = 17;
    public int minZoom = 16;
    public int maxZoom = 21;

    public string mbtilesName = "map.mbtiles";

    private TileController[,] grid;
    private MbTilesReader reader;

    private int centerTileX;
    private int centerTileY;

    private Vector2 lastPos;

    Dictionary<string, byte[]> cache = new Dictionary<string, byte[]>();

    void Start()
    {
        reader = new MbTilesReader(mbtilesName);

        // IIT Roorkee campus center
        double lat = 29.870;
        double lon = 77.895;

        TileMath.LatLonToTile(lat, lon, zoom, out centerTileX, out centerTileY);

        CreateGrid();
        LoadAllTiles();

        lastPos = mapContainer.anchoredPosition;
    }

    void Update()
    {
        Vector2 delta = mapContainer.anchoredPosition - lastPos;

        // Horizontal tile crossing
        if (Mathf.Abs(delta.x) >= tileSize)
        {
            int steps = Mathf.FloorToInt(delta.x / tileSize);
            lastPos += new Vector2(steps * tileSize, 0);

            if (steps > 0) ShiftLeft(steps);
            else ShiftRight(-steps);
        }

        // Vertical tile crossing
        if (Mathf.Abs(delta.y) >= tileSize)
        {
            int steps = Mathf.FloorToInt(delta.y / tileSize);
            lastPos += new Vector2(0, steps * tileSize);

            if (steps > 0) ShiftDown(steps);
            else ShiftUp(-steps);
        }
    }

    // ------------------------------------------------------------
    // CREATE GRID
    // ------------------------------------------------------------
    void CreateGrid()
    {
        grid = new TileController[gridSize, gridSize];
        int half = gridSize / 2;

        for (int gx = 0; gx < gridSize; gx++)
        {
            for (int gy = 0; gy < gridSize; gy++)
            {
                GameObject tileObj = Instantiate(tilePrefab, mapContainer);
                RectTransform rt = tileObj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(tileSize, tileSize);

                float px = (gx - half) * tileSize;
                float py = -(gy - half) * tileSize;

                rt.anchoredPosition = new Vector2(px, py);

                grid[gx, gy] = tileObj.GetComponent<TileController>();
            }
        }
    }

    // ------------------------------------------------------------
    // LOAD TILE
    // ------------------------------------------------------------
    IEnumerator LoadTile(int gx, int gy, int z, int tx, int ty)
    {
        string key = $"{z}/{tx}/{ty}";
        byte[] bytes;

        if (!cache.TryGetValue(key, out bytes))
        {
            bytes = reader.GetTileBytes(z, tx, ty);
            cache[key] = bytes;
        }

        TileController t = grid[gx, gy];
        t.tileX = tx;
        t.tileY = ty;
        t.zoom = z;
        t.SetBytes(bytes);

        yield return null;
    }

    // ------------------------------------------------------------
    // LOAD ENTIRE GRID
    // ------------------------------------------------------------
    public void LoadAllTiles()
    {
        int half = gridSize / 2;

        for (int gx = 0; gx < gridSize; gx++)
        {
            for (int gy = 0; gy < gridSize; gy++)
            {
                int tx = centerTileX + (gx - half);
                int ty = centerTileY + (gy - half);

                StartCoroutine(LoadTile(gx, gy, zoom, tx, ty));
            }
        }
    }

    // ------------------------------------------------------------
    // ZOOM
    // ------------------------------------------------------------
    public void ChangeZoom(int newZoom)
    {
        if (newZoom < minZoom || newZoom > maxZoom) return;
        zoom = newZoom;

        double lat, lon;
        TileMath.TileToLatLon(centerTileX, centerTileY, zoom, out lat, out lon);
        TileMath.LatLonToTile(lat, lon, zoom, out centerTileX, out centerTileY);

        LoadAllTiles();
    }

    // ============================================================
    // OPTIMIZED TILE RECYCLING — PERFECT GOOGLE MAPS BEHAVIOR
    // ============================================================

    // ----------------------- LEFT -------------------------------
    void ShiftLeft(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int last = gridSize - 1;

            TileController[] rightCol = new TileController[gridSize];
            for (int y = 0; y < gridSize; y++)
                rightCol[y] = grid[last, y];

            for (int x = last; x > 0; x--)
                for (int y = 0; y < gridSize; y++)
                    grid[x, y] = grid[x - 1, y];

            for (int y = 0; y < gridSize; y++)
            {
                grid[0, y] = rightCol[y];
                RectTransform rt = rightCol[y].GetComponent<RectTransform>();
                rt.anchoredPosition -= new Vector2(tileSize * gridSize, 0);
            }

            centerTileX--;

            for (int y = 0; y < gridSize; y++)
            {
                int tx = centerTileX - gridSize / 2;
                int ty = centerTileY + (y - gridSize / 2);
                StartCoroutine(LoadTile(0, y, zoom, tx, ty));
            }
        }
    }

    // ----------------------- RIGHT ------------------------------
    void ShiftRight(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int last = gridSize - 1;

            TileController[] leftCol = new TileController[gridSize];
            for (int y = 0; y < gridSize; y++)
                leftCol[y] = grid[0, y];

            for (int x = 0; x < last; x++)
                for (int y = 0; y < gridSize; y++)
                    grid[x, y] = grid[x + 1, y];

            for (int y = 0; y < gridSize; y++)
            {
                grid[last, y] = leftCol[y];
                RectTransform rt = leftCol[y].GetComponent<RectTransform>();
                rt.anchoredPosition += new Vector2(tileSize * gridSize, 0);
            }

            centerTileX++;

            for (int y = 0; y < gridSize; y++)
            {
                int tx = centerTileX + gridSize / 2;
                int ty = centerTileY + (y - gridSize / 2);
                StartCoroutine(LoadTile(last, y, zoom, tx, ty));
            }
        }
    }

    // ------------------------ UP --------------------------------
    void ShiftUp(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int last = gridSize - 1;

            TileController[] bottomRow = new TileController[gridSize];
            for (int x = 0; x < gridSize; x++)
                bottomRow[x] = grid[x, last];

            for (int y = last; y > 0; y--)
                for (int x = 0; x < gridSize; x++)
                    grid[x, y] = grid[x, y - 1];

            for (int x = 0; x < gridSize; x++)
            {
                grid[x, 0] = bottomRow[x];
                RectTransform rt = bottomRow[x].GetComponent<RectTransform>();
                rt.anchoredPosition += new Vector2(0, tileSize * gridSize);
            }

            centerTileY--;

            for (int x = 0; x < gridSize; x++)
            {
                int tx = centerTileX + (x - gridSize / 2);
                int ty = centerTileY - gridSize / 2;
                StartCoroutine(LoadTile(x, 0, zoom, tx, ty));
            }
        }
    }

    // ----------------------- DOWN -------------------------------
    void ShiftDown(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int last = gridSize - 1;

            TileController[] topRow = new TileController[gridSize];
            for (int x = 0; x < gridSize; x++)
                topRow[x] = grid[x, 0];

            for (int y = 0; y < last; y++)
                for (int x = 0; x < gridSize; x++)
                    grid[x, y] = grid[x, y + 1];

            for (int x = 0; x < gridSize; x++)
            {
                grid[x, last] = topRow[x];
                RectTransform rt = topRow[x].GetComponent<RectTransform>();
                rt.anchoredPosition -= new Vector2(0, tileSize * gridSize);
            }

            centerTileY++;

            for (int x = 0; x < gridSize; x++)
            {
                int tx = centerTileX + (x - gridSize / 2);
                int ty = centerTileY + gridSize / 2;
                StartCoroutine(LoadTile(x, last, zoom, tx, ty));
            }
        }
    }
}
