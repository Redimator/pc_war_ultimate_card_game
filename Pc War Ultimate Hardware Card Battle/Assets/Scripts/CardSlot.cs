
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

            if (targetComponent != null && droppedData != null &&
                droppedData.cardType == CardType.Component)
            {
                CardSlot sourceSlot = oldSlot.GetComponent<CardSlot>();
                bool cameFromHand = sourceSlot != null && sourceSlot.isPlayerSlot &&
                    !manager.IsPlayerBattleSlot(sourceSlot.transform);

                if (cameFromHand && GetCardData(targetComponent) == droppedData)
                {
                    // Matching cards merge in place instead of swapping lanes.
                    card.parentAfterDrag = oldSlot;
                    manager.TryUpgradeDeployedComponent(card, targetComponent);
                    return;
                }
            }

            if (droppedData != null && droppedData.cardType == CardType.Support)
            {
                if (targetComponent == null || droppedData.supportEffect == SupportEffect.Stun)
                    return;

                // A healing-only support has no effect on a component at full health.
                // Leave parentAfterDrag untouched so the card returns to the hand.
                if (droppedData.supportEffect == SupportEffect.Heal)
                {
                    CardDisplay targetDisplay = targetComponent
                        .GetComponentInChildren<CardDisplay>(true);

                    if (targetDisplay == null ||
                        targetDisplay.CurrentHealth >= targetDisplay.CurrentMaxHealth)
                        return;
                }

                card.parentAfterDrag = transform;
                return;
            }

            // Swap components between lanes, or swap a hand component into an
            // occupied lane and return the old one to the hand.
            if (targetComponent != null)
            {
                CardSlot sourceSlot = oldSlot.GetComponent<CardSlot>();
                bool cameFromHand = sourceSlot != null && sourceSlot.isPlayerSlot &&
                    !manager.IsPlayerBattleSlot(sourceSlot.transform);
                bool cameFromBattle = sourceSlot != null && sourceSlot.isPlayerSlot &&
                    manager.IsPlayerBattleSlot(sourceSlot.transform);

                if (droppedData == null || droppedData.cardType != CardType.Component ||
                    (!cameFromHand && !cameFromBattle))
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
                CardSlot sourceSlot = oldSlot.GetComponent<CardSlot>();
                bool cameFromPlayerHand = sourceSlot != null && manager != null &&
                    sourceSlot.isPlayerSlot &&
                    !manager.IsPlayerBattleSlot(sourceSlot.transform);
                bool cameFromBattle = sourceSlot != null && manager != null &&
                    manager.IsPlayerBattleSlot(sourceSlot.transform);

                // Matching components can merge directly in the hand before
                // either copy is played into a battle lane.
                if (cameFromPlayerHand && droppedData != null &&
                    droppedData.cardType == CardType.Component &&
                    GetCardData(otherCard) == droppedData)
                {
                    card.parentAfterDrag = oldSlot;
                    manager.TryUpgradeHandComponent(card, otherCard);
                    return;
                }

                // Returning a deployed component into an occupied hand slot
                // puts that hand component onto the vacated lane. Keep this
                // swap within the normal per-turn component play limit.
                if (cameFromBattle &&
                    (GetCardData(otherCard)?.cardType != CardType.Component ||
                     !manager.CanPlayComponentFromHand))
                {
                    return;
                }

                otherCard.transform.SetParent(oldSlot, false);
                otherCard.GetComponent<RectTransform>().anchoredPosition =
                    Vector2.zero;

                if (cameFromBattle)
                {
                    otherCard.GetComponentInChildren<CardHover>(true)
                        ?.RefreshRestPosition();
                    manager.NotifyPlayerPlayedCard(
                        otherCard, sourceSlot, transform);
                }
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
