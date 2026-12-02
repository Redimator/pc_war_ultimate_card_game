
using UnityEngine;
using UnityEngine.EventSystems;

public class CardSlot : MonoBehaviour, IDropHandler
{
    public bool isPlayerSlot = true;

    public void OnDrop(PointerEventData eventData)
    {
        if (!isPlayerSlot)
            return;

        GameObject droppedObject = eventData.pointerDrag;

        if (droppedObject == null)
            return;

        DraggableCard card =
            droppedObject.GetComponent<DraggableCard>();

        if (card == null || card.parentAfterDrag == null)
            return;

        Transform oldSlot = card.parentAfterDrag;

        DraggableCard otherCard =
            GetComponentInChildren<DraggableCard>();

        if (otherCard != null && otherCard != card)
        {
            otherCard.transform.SetParent(oldSlot, false);
            otherCard.GetComponent<RectTransform>().anchoredPosition =
                Vector2.zero;
        }

        card.parentAfterDrag = transform;
    }
}
