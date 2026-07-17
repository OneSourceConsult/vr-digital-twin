using UnityEngine;
using UnityEngine.EventSystems;

public class BlockDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public void OnBeginDrag(PointerEventData eventData)
    {
        eventData.pointerDrag = null; // Cancela o drag neste objeto
    }

    public void OnDrag(PointerEventData eventData)
    {
        // vazio de propósito
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // vazio
    }
}
