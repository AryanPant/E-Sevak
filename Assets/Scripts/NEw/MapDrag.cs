using UnityEngine;
using UnityEngine.EventSystems;

public class MapDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    public RectTransform mapContainer;
    Vector2 last;

    public void OnBeginDrag(PointerEventData e)
    {
        last = e.position;
    }

    public void OnDrag(PointerEventData e)
    {
        Vector2 delta = e.position - last;
        mapContainer.anchoredPosition += delta;
        last = e.position;
    }
}
