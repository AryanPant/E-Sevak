using UnityEngine;
using UnityEngine.EventSystems;

public class MapZoom : MonoBehaviour, IScrollHandler
{
    public TileGridManager grid;
    public float zoomSpeed = 1;

    public void OnScroll(PointerEventData e)
    {
        if (e.scrollDelta.y > 0)
            ZoomIn();
        else if (e.scrollDelta.y < 0)
            ZoomOut();
    }

    public void ZoomIn()
    {
        int newZoom = Mathf.Min(grid.maxZoom, grid.zoom + 1);
        if (newZoom != grid.zoom)
            grid.ChangeZoom(newZoom);
    }

    public void ZoomOut()
    {
        int newZoom = Mathf.Max(grid.minZoom, grid.zoom - 1);
        if (newZoom != grid.zoom)
            grid.ChangeZoom(newZoom);
    }
}
