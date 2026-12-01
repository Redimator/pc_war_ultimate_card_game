using UnityEngine;
using UnityEngine.EventSystems;

public class BoardSlot : MonoBehaviour, IDropHandler
{
    public bool isPlayerSlot;
    public CardView occupant;

    public void OnDrop(PointerEventData eventData)
    {
        CardView card = eventData.pointerDrag
            ? eventData.pointerDrag.GetComponent<CardView>()
            : null;

        if (card == null || card.data == null)
            return;

        if (card.data.cardType != CardType.Hardware)
            return;

        if (card.manager != null &&
            card.manager.TryDeploy(card, this))
        {
            card.dropAccepted = true;
        }
    }
}