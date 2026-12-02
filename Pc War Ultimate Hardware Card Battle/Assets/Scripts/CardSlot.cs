
using UnityEngine;

public class CardSlot : MonoBehaviour
{
    public DraggableCard CurrentCard { get; private set; }

    public bool IsOccupied => CurrentCard != null;

    public bool TryPlaceCard(DraggableCard card)
    {
        if (IsOccupied && CurrentCard != card)
            return false;

        CurrentCard = card;

        card.transform.SetParent(transform, false);

        RectTransform cardRect =
            card.GetComponent<RectTransform>();

        cardRect.anchoredPosition = Vector2.zero;

        return true;
    }

    public void RemoveCard(DraggableCard card)
    {
        if (CurrentCard == card)
            CurrentCard = null;
    }
}
