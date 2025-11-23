using UnityEngine;

public class OSMInteraction : MonoBehaviour
{
    public OSMMapManager mapManager;
    private Vector3 lastMousePos;
    private bool dragging = false;

    void Update()
    {
        // Desktop mouse drag
        if (Input.GetMouseButtonDown(0))
        {
            dragging = true;
            lastMousePos = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
            dragging = false;

        if (dragging)
        {
            Vector3 delta = Input.mousePosition - lastMousePos;
            lastMousePos = Input.mousePosition;

            // sensitivity tuning
            double lonDelta = -delta.x * 0.0006 * (1.0 / Mathf.Max(1, mapManager.zoom - 10));
            double latDelta = delta.y * 0.0006 * (1.0 / Mathf.Max(1, mapManager.zoom - 10));

            mapManager.centerLon += lonDelta;
            mapManager.centerLat += latDelta;
            mapManager.Reload();
        }

        // Scroll wheel zoom
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0f)
        {
            mapManager.zoom = Mathf.Clamp(mapManager.zoom + (int)scroll, 1, 19);
            mapManager.Reload();
        }

        // Touch: simple single-finger drag for pan
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Moved)
            {
                Vector2 delta = t.deltaPosition;
                double lonDelta = -delta.x * 0.0006 * (1.0 / Mathf.Max(1, mapManager.zoom - 10));
                double latDelta = delta.y * 0.0006 * (1.0 / Mathf.Max(1, mapManager.zoom - 10));

                mapManager.centerLon += lonDelta;
                mapManager.centerLat += latDelta;
                mapManager.Reload();
            }
        }

        // Touch pinch zoom (two fingers)
        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
            {
                float prevDist = (t0.position - t0.deltaPosition - (t1.position - t1.deltaPosition)).magnitude;
                float curDist = (t0.position - t1.position).magnitude;
                float diff = curDist - prevDist;
                if (Mathf.Abs(diff) > 2f)
                {
                    int change = diff > 0 ? 1 : -1;
                    mapManager.zoom = Mathf.Clamp(mapManager.zoom + change, 1, 19);
                    mapManager.Reload();
                }
            }
        }
    }
}
