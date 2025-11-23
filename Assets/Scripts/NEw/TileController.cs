using UnityEngine;
using UnityEngine.UI;

public class TileController : MonoBehaviour
{
    public RawImage img;     // assign in prefab
    public int tileX, tileY, zoom;

    private Texture2D tex;

    public void SetBytes(byte[] bytes)
    {
        if (bytes == null)
        {
            img.texture = Texture2D.whiteTexture;
            return;
        }

        if (tex == null)
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);

        tex.LoadImage(bytes);
        tex.Apply();

        img.texture = tex;
    }
}
