using System.Collections.Generic;
using UnityEngine;
using System.IO;
using SQLite4Unity3d;

public class TileRecord
{
    public byte[] tile_data { get; set; }
}

public class MbTilesReader
{
    private SQLiteConnection conn;

    public MbTilesReader(string fileName)
    {
        string sourcePath = Path.Combine(Application.streamingAssetsPath, fileName);
        string destPath   = Path.Combine(Application.persistentDataPath, fileName);

        // Copy MBTiles file if it does not exist already
        if (!File.Exists(destPath))
        {
            Debug.Log("Copying MBTiles to persistent path...");

            if (sourcePath.Contains("://"))   // Android / WebGL
            {
                var www = new WWW(sourcePath);
                while (!www.isDone) { }

                File.WriteAllBytes(destPath, www.bytes);
            }
            else
            {
                File.Copy(sourcePath, destPath, true);
            }
        }

        // Now open the REAL file
        conn = new SQLiteConnection(destPath, SQLiteOpenFlags.ReadOnly);
        Debug.Log("MBTiles opened at: " + destPath);
    }

    public byte[] GetTileBytes(int z, int x, int y)
    {
        int max = 1 << z;
        int flippedY = max - 1 - y;

        var res = conn.Query<TileRecord>(
            "SELECT tile_data FROM tiles WHERE zoom_level=? AND tile_column=? AND tile_row=? LIMIT 1",
            z, x, flippedY
        );

        if (res == null || res.Count == 0)
            return null;

        return res[0].tile_data;
    }
}
