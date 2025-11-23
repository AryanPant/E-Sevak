using UnityEngine;
using UnityEngine.EventSystems;

public class SmartViewportDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    Vector2 lastPos;
    SmartViewportMapController mapController;
    
    // Inertia
    Vector2 velocity;
    bool isDragging = false;
    public float inertiaDamping = 0.95f;
    
    void Start()
    {
        mapController = FindFirstObjectByType<SmartViewportMapController>();
        
        if (mapController == null)
        {
            Debug.LogError("SmartViewportMapController not found!");
        }
    }
    
    void Update()
    {
        // Apply inertia when not dragging
        if (!isDragging && velocity.magnitude > 0.5f)
        {
            ApplyDelta(velocity);
            velocity *= inertiaDamping;
        }
        else if (!isDragging)
        {
            velocity = Vector2.zero;
        }
    }
    
    public void OnPointerDown(PointerEventData e)
    {
        lastPos = e.position;
        velocity = Vector2.zero;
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
        if (mapController == null) return;
        
        Vector2 delta = e.position - lastPos;
        ApplyDelta(delta);
        
        velocity = Vector2.Lerp(velocity, delta, 0.5f);
        lastPos = e.position;
    }
    
    public void OnEndDrag(PointerEventData e)
    {
        isDragging = false;
    }
    
    void ApplyDelta(Vector2 d)
    {
        if (mapController == null) return;
        
        // Natural drag direction
        double deltaLat = d.y * mapController.dragToLat;
        double deltaLon = -d.x * mapController.dragToLon;
        
        mapController.UpdatePosition(deltaLat, deltaLon);
    }
}