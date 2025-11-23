using UnityEngine;
using UnityEngine.EventSystems;

public class OptimizedMapDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    Vector2 lastPos;
    OptimizedMapController map;
    
    // Inertia (smooth momentum like Google Maps)
    Vector2 velocity;
    bool isDragging = false;
    float inertiaDecay = 0.92f; // How quickly momentum fades (0-1)

    void Start()
    {
        map = FindFirstObjectByType<OptimizedMapController>();
        
        if (map == null)
        {
            Debug.LogError("OptimizedMapController not found in scene!");
        }
    }

    void Update()
    {
        // Apply inertia when not dragging
        if (!isDragging && velocity.magnitude > 0.1f)
        {
            ApplyDelta(velocity * Time.deltaTime * 60f); // Normalize for framerate
            velocity *= inertiaDecay;
        }
        else if (!isDragging)
        {
            velocity = Vector2.zero;
        }
    }

    public void OnPointerDown(PointerEventData e)
    {
        lastPos = e.position;
        velocity = Vector2.zero; // Stop inertia when touching
        isDragging = false;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        lastPos = e.position;
        isDragging = true;
        velocity = Vector2.zero;
    }

    public void OnDrag(PointerEventData e)
    {
        if (map == null) return;
        
        Vector2 delta = e.position - lastPos;
        ApplyDelta(delta);
        
        // Store velocity for inertia
        velocity = delta;
        
        lastPos = e.position;
    }

    public void OnEndDrag(PointerEventData e)
    {
        isDragging = false;
        // velocity keeps its value for inertia
    }

    void ApplyDelta(Vector2 d)
    {
        if (map == null) return;
        
        float zoomFactor = Mathf.Pow(2f, map.zoom - 19);

        // REVERSED: Now drags in natural direction like Google Maps
        map.latitude -= (d.y * map.dragToLat) / zoomFactor;  // Changed + to -
        map.longitude += (d.x * map.dragToLon) / zoomFactor; // Changed - to +
    }
}