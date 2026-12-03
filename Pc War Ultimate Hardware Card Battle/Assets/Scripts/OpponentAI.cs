using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Chooses component lanes and support targets for the opponent.</summary>
public class OpponentAI : MonoBehaviour
{
    [Header("Opponent Hand")]
    [SerializeField] private Transform opponentHand;

    [Header("Battle Slots")]
    [SerializeField] private Transform[] opponentSlots;

    [Header("Decision Timing")]
    [SerializeField, Min(0f)] private float decisionDelay = 0.55f;

    // ----------------------------------------------------------------------
    // Turn planning
    // ----------------------------------------------------------------------

    public IEnumerator PlayTurn(int componentPlays, Transform playerSlots, BattleTurnManager turnManager)
    {
        yield return PlayComponents(componentPlays, playerSlots);
        yield return PlaySupport(turnManager, playerSlots);
    }

    private IEnumerator PlayComponents(int playLimit, Transform playerSlots)
    {
        int playsMade = 0;
        while (playsMade < playLimit)
        {
            FindBestMove(playerSlots, out DraggableCard card, out Transform lane);
            if (card == null || lane == null)
                yield break;

            yield return new WaitForSeconds(decisionDelay);

            // A lane can become occupied during the delay, so recheck before placing.
            if (GetCardInSlot(lane) != null)
                continue;

            PlayCardIntoLane(card, lane);
            playsMade++;
        }
    }

    private IEnumerator PlaySupport(BattleTurnManager turnManager, Transform playerSlots)
    {
        // Limit support usage to one play each turn to keep effects readable.
        DraggableCard supportCard = FindBestSupport();
        if (supportCard == null)
            yield break;

        bool targetIsPlayer;
        DraggableCard targetCard = FindBestSupportTarget(supportCard, playerSlots, out targetIsPlayer);
        if (targetCard == null)
            yield break;

        yield return new WaitForSeconds(decisionDelay * 0.6f);
        turnManager.UseSupportCard(supportCard, targetCard, false, targetIsPlayer);
    }

    public bool AllSlotsFilled()
    {
        if (opponentSlots == null || opponentSlots.Length == 0)
            return false;

        foreach (Transform slot in opponentSlots)
        {
            if (slot != null && GetCardInSlot(slot) == null)
                return false;
        }

        return true;
    }

    // ----------------------------------------------------------------------
    // Component placement decisions
    // ----------------------------------------------------------------------

    private void FindBestMove(Transform playerSlots, out DraggableCard bestCard, out Transform bestLane)
    {
        bestCard = null;
        bestLane = null;
        float bestScore = float.NegativeInfinity;
        List<DraggableCard> handCards = GetCardsInHand();

        if (opponentSlots == null)
            return;

        for (int laneIndex = 0; laneIndex < opponentSlots.Length; laneIndex++)
        {
            Transform lane = opponentSlots[laneIndex];
            if (lane == null || GetCardInSlot(lane) != null)
                continue;

            CardData playerComponent = GetPlayerComponentData(playerSlots, laneIndex);
            foreach (DraggableCard card in handCards)
            {
                CardData component = GetCardData(card);
                if (component == null || component.cardType != CardType.Component)
                    continue;

                float score = ScoreComponentForLane(component, playerComponent);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCard = card;
                    bestLane = lane;
                }
            }
        }
    }

    private static CardData GetPlayerComponentData(Transform playerSlots, int laneIndex)
    {
        if (playerSlots == null || laneIndex >= playerSlots.childCount)
            return null;

        DraggableCard card = FindComponentCard(playerSlots.GetChild(laneIndex));
        return GetCardData(card);
    }

    private static float ScoreComponentForLane(CardData component, CardData playerComponent)
    {
        float score = component.attack * 2f + component.defense + component.health * 0.5f;

        if (playerComponent != null)
        {
            int damageToPlayer = Mathf.Max(1, component.attack - playerComponent.defense);
            int damageToOpponent = Mathf.Max(1, playerComponent.attack - component.defense);
            score += damageToPlayer * 1.5f - damageToOpponent;
        }

        // Small random value makes equal choices less predictable.
        return score + Random.Range(0f, 0.2f);
    }

    // ----------------------------------------------------------------------
    // Support card decisions
    // ----------------------------------------------------------------------

    private DraggableCard FindBestSupport()
    {
        foreach (DraggableCard card in GetCardsInHand())
        {
            CardData data = GetCardData(card);
            if (data != null && data.cardType == CardType.Support && data.supportEffect != SupportEffect.None)
                return card;
        }

        return null;
    }

    private DraggableCard FindBestSupportTarget(DraggableCard supportCard, Transform playerSlots, out bool targetIsPlayer)
    {
        CardData support = GetCardData(supportCard);
        targetIsPlayer = support != null && support.supportEffect == SupportEffect.Stun;

        Transform[] targetSlots = targetIsPlayer
            ? GetChildSlots(playerSlots)
            : opponentSlots;
        if (targetSlots == null)
            return null;

        DraggableCard bestTarget = null;
        float bestValue = float.NegativeInfinity;

        foreach (Transform lane in targetSlots)
        {
            DraggableCard card = FindComponentCard(lane);
            CardDisplay display = GetCardDisplay(card);
            if (display == null || display.Data == null)
                continue;

            if (support.supportEffect == SupportEffect.Heal && display.CurrentHealth >= display.Data.health)
                continue;

            float value = ScoreSupportTarget(support.supportEffect, display);
            value += Random.Range(0f, 0.1f);
            if (value > bestValue)
            {
                bestValue = value;
                bestTarget = card;
            }
        }

        return bestTarget;
    }

    private static float ScoreSupportTarget(SupportEffect effect, CardDisplay card)
    {
        return effect switch
        {
            SupportEffect.Heal => card.Data.health - card.CurrentHealth,
            SupportEffect.AttackBuff => card.CurrentAttack * 2f,
            SupportEffect.DefenseBuff => card.CurrentDefense * 2f,
            SupportEffect.HealAndBuff => card.Data.health - card.CurrentHealth + card.CurrentAttack,
            SupportEffect.SpeedBuff => card.CurrentSpeed * 2f,
            SupportEffect.Stun => card.CurrentAttack * 2f + card.CurrentSpeed,
            SupportEffect.Shield => card.CurrentHealth - card.CurrentShield,
            _ => -1f
        };
    }

    // ----------------------------------------------------------------------
    // Board and card lookup helpers
    // ----------------------------------------------------------------------

    private List<DraggableCard> GetCardsInHand()
    {
        List<DraggableCard> cards = new List<DraggableCard>();
        if (opponentHand == null)
            return cards;

        foreach (Transform handSlot in opponentHand)
        {
            DraggableCard card = handSlot.GetComponentInChildren<DraggableCard>(true);
            if (card != null)
                cards.Add(card);
        }

        return cards;
    }

    private static Transform[] GetChildSlots(Transform root)
    {
        if (root == null)
            return null;

        Transform[] slots = new Transform[root.childCount];
        for (int i = 0; i < root.childCount; i++)
            slots[i] = root.GetChild(i);
        return slots;
    }

    private static void PlayCardIntoLane(DraggableCard card, Transform lane)
    {
        RectTransform rect = card.GetComponent<RectTransform>();
        if (rect == null)
            return;

        rect.SetParent(lane, false);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;

        CardFlip flip = card.GetComponent<CardFlip>();
        if (flip != null)
            flip.SetFaceDown(false);

        CardData data = GetCardData(card);
        string cardName = data != null ? data.cardName : card.name;
        Debug.Log($"Opponent played {cardName} in lane {lane.GetSiblingIndex() + 1}.");
    }

    private static DraggableCard FindComponentCard(Transform lane)
    {
        if (lane == null)
            return null;

        DraggableCard[] cards = lane.GetComponentsInChildren<DraggableCard>(true);
        foreach (DraggableCard card in cards)
        {
            CardData data = GetCardData(card);
            if (data != null && data.cardType == CardType.Component)
                return card;
        }

        return null;
    }

    private static DraggableCard GetCardInSlot(Transform slot)
    {
        return slot != null ? slot.GetComponentInChildren<DraggableCard>(true) : null;
    }

    private static CardDisplay GetCardDisplay(DraggableCard card)
    {
        return card != null ? card.GetComponentInChildren<CardDisplay>(true) : null;
    }

    private static CardData GetCardData(DraggableCard card)
    {
        CardDisplay display = GetCardDisplay(card);
        return display != null ? display.Data : null;
    }
}
