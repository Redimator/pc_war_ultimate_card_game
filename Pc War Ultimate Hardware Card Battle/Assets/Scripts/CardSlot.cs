
using UnityEngine;
using UnityEngine.EventSystems;

public class CardSlot : MonoBehaviour, IDropHandler
{
    public bool isPlayerSlot = true;

    public void OnDrop(PointerEventData eventData)
    {
        GameObject droppedObject = eventData.pointerDrag;

        if (droppedObject == null)
            return;

        DraggableCard card =
            droppedObject.GetComponent<DraggableCard>();

        if (card == null || card.parentAfterDrag == null)
            return;

        Transform oldSlot = card.parentAfterDrag;

        BattleTurnManager manager = BattleTurnManager.Instance;
        bool isBattleSlot = manager != null && manager.IsPlayerBattleSlot(transform);
        bool isOpponentBattleSlot = manager != null && manager.IsOpponentBattleSlot(transform);
        CardData droppedData = GetCardData(card);

        // The only support that can target an opponent is EMP/Stun.
        if (isOpponentBattleSlot)
        {
            if (droppedData != null && droppedData.cardType == CardType.Support &&
                droppedData.supportEffect == SupportEffect.Stun && FindComponentCard() != null)
                card.parentAfterDrag = transform;

            return;
        }

        if (!isPlayerSlot)
            return;

        if (isBattleSlot)
        {
            DraggableCard targetComponent = FindComponentCard();

            if (droppedData != null && droppedData.cardType == CardType.Support)
            {
                if (targetComponent == null || droppedData.supportEffect == SupportEffect.Stun)
                    return;

                card.parentAfterDrag = transform;
                return;
            }

            // Dropping a hand component on an occupied lane swaps the old one back
            // into the hand slot where the new card came from.
            if (targetComponent != null)
            {
                CardSlot sourceSlot = oldSlot.GetComponent<CardSlot>();
                bool cameFromHand = sourceSlot != null && sourceSlot.isPlayerSlot &&
                    !manager.IsPlayerBattleSlot(sourceSlot.transform);

                if (droppedData == null || droppedData.cardType != CardType.Component || !cameFromHand)
                    return;

                targetComponent.transform.SetParent(oldSlot, false);
                RectTransform oldCardRect = targetComponent.GetComponent<RectTransform>();
                if (oldCardRect != null)
                {
                    oldCardRect.anchoredPosition = Vector2.zero;
                    oldCardRect.localRotation = Quaternion.identity;
                }

                targetComponent.GetComponentInChildren<CardHover>(true)?.RefreshRestPosition();
            }
        }
        else
        {
            DraggableCard otherCard = GetComponentInChildren<DraggableCard>();

            if (otherCard != null && otherCard != card)
            {
                otherCard.transform.SetParent(oldSlot, false);
                otherCard.GetComponent<RectTransform>().anchoredPosition =
                    Vector2.zero;
            }
        }

        card.parentAfterDrag = transform;
    }

    private DraggableCard FindComponentCard()
    {
        DraggableCard[] cards = GetComponentsInChildren<DraggableCard>(true);
        foreach (DraggableCard card in cards)
        {
            CardData data = GetCardData(card);
            if (data != null && data.cardType == CardType.Component)
                return card;
        }

        return null;
    }

    private static CardData GetCardData(DraggableCard card)
    {
        CardDisplay display = card != null
            ? card.GetComponentInChildren<CardDisplay>(true)
            : null;
        return display != null ? display.Data : null;
    }
}
