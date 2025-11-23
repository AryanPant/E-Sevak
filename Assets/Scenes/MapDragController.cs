using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(TileEngine))]
public class MapDragController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Pan/Drag Settings")]
    [Tooltip("Keyboard pan speed (degrees per frame)")]
    public float keyboardPanSpeed = 0.000012f;
    
    [Tooltip("Drag sensitivity (higher = more sensitive)")]
    public float dragSensitivity = 1.0f;
    
    [Header("Mouse Drag Settings")]
    [Tooltip("Enable mouse drag in editor/standalone")]
    public bool enableMouseDrag = true;

    [Header("Zoom Controls")]
    [Tooltip("Mouse scroll zoom speed")]
    public float scrollZoomSpeed = 1f;

    private TileEngine tileEngine;
    private bool isDragging = false;
    private Vector2 lastDragPosition;
    private Camera uiCamera; // cache for UI camera if using overlay

    void Awake()
    {
        tileEngine = GetComponent<TileEngine>();
    }

    void Start()
    {
        // Try to find UI camera if canvas is in screen space camera mode
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            uiCamera = canvas.worldCamera;
        }
    }

    void Update()
    {
        HandleKeyboardInput();
        HandleMouseScrollZoom();
        
        if (enableMouseDrag)
        {
            HandleMouseDragFallback();
        }
    }

    private void HandleKeyboardInput()
    {
        // Keyboard panning
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            tileEngine.UpdateMapCenter(
                tileEngine.latitude + keyboardPanSpeed,
                tileEngine.longitude
            );
        }
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            tileEngine.UpdateMapCenter(
                tileEngine.latitude - keyboardPanSpeed,
                tileEngine.longitude
            );
        }
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            tileEngine.UpdateMapCenter(
                tileEngine.latitude,
                tileEngine.longitude - keyboardPanSpeed
            );
        }
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            tileEngine.UpdateMapCenter(
                tileEngine.latitude,
                tileEngine.longitude + keyboardPanSpeed
            );
        }
    }

    private void HandleMouseScrollZoom()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            int zoomDelta = scroll > 0 ? 1 : -1;
            int newZoom = Mathf.Clamp(tileEngine.zoom + zoomDelta, 16, 21);
            tileEngine.SetZoom(newZoom);
        }
    }

    private void HandleMouseDragFallback()
    {
        // Mouse drag support for editor/standalone
        if (Input.GetMouseButtonDown(0))
        {
            isDragging = true;
            lastDragPosition = Input.mousePosition;
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            Vector2 currentPos = Input.mousePosition;
            Vector2 delta = currentPos - lastDragPosition;
            ApplyDrag(delta);
            lastDragPosition = currentPos;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }
    }

    // UI Event Handlers for touch/pointer input
    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
        lastDragPosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            Vector2 delta = eventData.position - lastDragPosition;
            ApplyDrag(delta);
            lastDragPosition = eventData.position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private void ApplyDrag(Vector2 screenDelta)
    {
        // Convert screen pixel delta to lat/lon delta
        // Google Maps: drag right = world moves right = increase longitude
        // Google Maps: drag up = world moves up = increase latitude
        
        float zoomScale = Mathf.Pow(2f, 19 - tileEngine.zoom);
        
        // Base conversion factors
        float baseLatFactor = 0.00000015f;
        float baseLonFactor = 0.00000015f;
        
        // Calculate deltas
        float latDelta = screenDelta.y * baseLatFactor * zoomScale * dragSensitivity;
        float lonDelta = screenDelta.x * baseLonFactor * zoomScale * dragSensitivity;
        
        // Update latitude and longitude directly
        tileEngine.UpdateMapCenter(
            tileEngine.latitude + latDelta,
            tileEngine.longitude + lonDelta
        );
    }

    // Public methods for external control
    public void PanTo(double latitude, double longitude, float duration = 0f)
    {
        if (duration <= 0f)
        {
            tileEngine.UpdateMapCenter(latitude, longitude);
        }
        else
        {
            StartCoroutine(AnimatePan(latitude, longitude, duration));
        }
    }

    public void ZoomTo(int zoom, float duration = 0f)
    {
        if (duration <= 0f)
        {
            tileEngine.SetZoom(zoom);
        }
        else
        {
            // Smooth zoom animation is handled by TileEngine's zoomSmooth parameter
            tileEngine.SetZoom(zoom);
        }
    }

    private System.Collections.IEnumerator AnimatePan(double targetLat, double targetLon, float duration)
    {
        double startLat = tileEngine.latitude;
        double startLon = tileEngine.longitude;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            
            // Smooth easing
            t = t * t * (3f - 2f * t); // Smoothstep
            
            double newLat = startLat + (targetLat - startLat) * t;
            double newLon = startLon + (targetLon - startLon) * t;
            
            tileEngine.UpdateMapCenter(newLat, newLon);
            
            yield return null;
        }

        tileEngine.UpdateMapCenter(targetLat, targetLon);
    }
}