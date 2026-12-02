using UnityEngine;
using UnityEngine.EventSystems;

public class SlotDropZone : MonoBehaviour, IDropHandler
{
    private CardSlot slot;

    private void Awake()
    {
        slot = GetComponent<CardSlot>();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null)
            return;

        DraggableCard card =
            eventData.pointerDrag.GetComponent<DraggableCard>();

        if (card != null && slot != null)
            slot.TryPlaceCard(card);
    }
}