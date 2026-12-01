using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Put on the strip's viewport (it needs a raycast-target Graphic). Buttons inside it still get taps: a press that
// turns into a drag is handed to this component and the button's click is cancelled by the event system.
public sealed class SwipeArea : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public event Action DragStarted;
    public event Action<float> Dragged;    // total horizontal travel since the drag began, in this rect's local units
    public event Action<float> DragEnded;  // same, at release

    private RectTransform rect;
    private Vector2 pressLocal;
    private bool dragging;

    private void Awake()
    {
        rect = (RectTransform)transform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = TryLocal(eventData.pressPosition, eventData.pressEventCamera, out pressLocal);
        if (dragging)
        {
            DragStarted?.Invoke();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragging && TryLocal(eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            Dragged?.Invoke(local.x - pressLocal.x);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
        {
            return;
        }

        dragging = false;
        Vector2 local;
        float travel = TryLocal(eventData.position, eventData.pressEventCamera, out local) ? local.x - pressLocal.x : 0f;
        DragEnded?.Invoke(travel);
    }

    private bool TryLocal(Vector2 screenPoint, Camera eventCamera, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out local);
    }
}
