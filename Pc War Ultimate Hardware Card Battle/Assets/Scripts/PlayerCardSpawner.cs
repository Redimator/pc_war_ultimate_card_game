
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCardSpawner : MonoBehaviour
{
    [Header("Card Settings")]
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private CardData[] availableCards;
    [SerializeField] private Transform[] cardSlots;
    [SerializeField] private PlayerHandHover playerHandHover;
    [SerializeField] private Transform playerDeckPoint;
    [SerializeField] private Transform opponentDeckPoint;

    [Header("Spawn Settings")]
    [SerializeField] private float dealDelay = 0.8f;
    [SerializeField] private float moveDuration = 0.35f;
    [SerializeField] private bool testOnStart = true;

    [Header("Card Scale")]
    [SerializeField] private Vector3 movingCardScale = Vector3.one;
    [SerializeField] private Vector3 finalCardScale = Vector3.one;

    private readonly HashSet<Transform> reservedSlots = new();
    private readonly List<CardData> remainingCards = new();

    public bool IsOpponentSpawner =>
        cardSlots != null && cardSlots.Length > 0 &&
        opponentDeckPoint != null && GetDeckPoint(cardSlots[0]) == opponentDeckPoint;

    public bool IsInitialDealComplete { get; private set; }

    private void Start()
    {
        ResetCardPool();

        if (testOnStart)
            SpawnFiveCards();
        else
            IsInitialDealComplete = true;
    }

    private void ResetCardPool()
    {
        remainingCards.Clear();

        if (availableCards == null)
            return;

        foreach (CardData data in availableCards)
        {
            if (data != null && !remainingCards.Contains(data))
                remainingCards.Add(data);
        }
    }

    private Canvas GetCanvas()
    {
        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
            canvas = FindObjectOfType<Canvas>();

        return canvas;
    }

    private Transform GetDeckPoint(Transform slot)
    {
        string slotName = slot.name.ToLower();

        if (slotName.Contains("opponent") || slotName.Contains("enemy"))
            return opponentDeckPoint;

        Transform parent = slot.parent;

        while (parent != null)
        {
            string parentName = parent.name.ToLower();

            if (parentName.Contains("opponent") ||
                parentName.Contains("enemy"))
                return opponentDeckPoint;

            parent = parent.parent;
        }

        return playerDeckPoint;
    }

    private Transform FindEmptySlot()
    {
        foreach (Transform slot in cardSlots)
        {
            if (slot == null || reservedSlots.Contains(slot))
                continue;

            DraggableCard card =
                slot.GetComponentInChildren<DraggableCard>(true);

            if (card == null)
                return slot;
        }

        return null;
    }

    private CardData GetRandomCard()
    {
        return GetRandomCard(null);
    }

    private CardData GetRandomCard(CardData avoidCardData)
    {
        if (remainingCards.Count == 0)
            ResetCardPool();

        if (remainingCards.Count == 0)
        {
            Debug.LogWarning("No valid CardData assets assigned!");
            return null;
        }

        List<int> eligibleIndices = new List<int>();
        for (int i = 0; i < remainingCards.Count; i++)
        {
            if (remainingCards[i] != avoidCardData)
                eligibleIndices.Add(i);
        }

        int index = eligibleIndices.Count > 0
            ? eligibleIndices[Random.Range(0, eligibleIndices.Count)]
            : Random.Range(0, remainingCards.Count);
        CardData data = remainingCards[index];

        remainingCards.RemoveAt(index);

        return data;
    }

    public void SpawnCard()
    {
        DrawCardIntoEmptyHandSlot();
    }

    public bool HasEmptyHandSlot()
    {
        return FindEmptySlot() != null;
    }

    public bool DrawCardIntoEmptyHandSlot()
    {
        Transform slot = FindEmptySlot();
        if (slot == null)
            return false;

        CardData data = GetRandomCard();
        if (data == null)
            return false;

        reservedSlots.Add(slot);
        SpawnCardInstantly(slot, data);
        return true;
    }

    public string[] GetHandCardLabels()
    {
        if (cardSlots == null)
            return new string[0];

        string[] labels = new string[cardSlots.Length];
        for (int i = 0; i < cardSlots.Length; i++)
        {
            DraggableCard card = cardSlots[i] != null
                ? cardSlots[i].GetComponentInChildren<DraggableCard>(true)
                : null;
            CardDisplay display = card != null
                ? card.GetComponentInChildren<CardDisplay>(true)
                : null;

            if (display == null || display.Data == null)
            {
                labels[i] = string.Empty;
            }
            else if (display.Data.cardType == CardType.Component)
            {
                labels[i] =
                    $"{display.Data.cardName}  •  STAR {display.StarLevel}";
            }
            else
            {
                labels[i] = display.Data.cardName;
            }
        }

        return labels;
    }

    public void DrawCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (FindEmptySlot() == null)
                break;

            SpawnCard();
        }
    }

    /// <summary>Replaces the selected occupied hand slot with a fresh card.</summary>
    public bool RerollHand(int handSlotIndex)
    {
        if (cardSlots == null || handSlotIndex < 0 ||
            handSlotIndex >= cardSlots.Length)
            return false;

        Transform targetSlot = cardSlots[handSlotIndex];
        if (targetSlot == null)
            return false;

        DraggableCard cardToReplace =
            targetSlot.GetComponentInChildren<DraggableCard>(true);
        if (cardToReplace == null)
            return false;

        CardData replacementData = GetRandomCard(GetCardData(cardToReplace));
        if (replacementData == null)
            return false;

        if (cardToReplace != null)
            Destroy(cardToReplace.gameObject);

        reservedSlots.Add(targetSlot);
        SpawnCardInstantly(targetSlot, replacementData);

        return true;
    }

    private static CardData GetCardData(DraggableCard card)
    {
        CardDisplay display = card != null
            ? card.GetComponentInChildren<CardDisplay>(true)
            : null;
        return display != null ? display.Data : null;
    }

    public void SpawnFiveCards()
    {
        IsInitialDealComplete = false;
        StartCoroutine(DealCardsOneByOne());
    }

    public void ResetForNewMatch()
    {
        StopAllCoroutines();
        reservedSlots.Clear();
        ResetCardPool();
        IsInitialDealComplete = false;
        SpawnFiveCards();
    }

    private IEnumerator DealCardsOneByOne()
    {
        if (playerHandHover != null)
            playerHandHover.BeginDealing();

        for (int i = 0; i < 5; i++)
        {
            if (FindEmptySlot() == null)
                break;

            SpawnCard();

            if (i < 4 && FindEmptySlot() != null)
                yield return new WaitForSeconds(dealDelay);
        }

        // Wait for the last card's travel animation to finish before signaling
        // that the opening hand is ready.
        while (reservedSlots.Count > 0)
            yield return null;

        if (playerHandHover != null)
            playerHandHover.EndDealing();

        IsInitialDealComplete = true;
    }

    
    private void SpawnCardInstantly(Transform slot, CardData data)
    {
        Canvas canvas = GetCanvas();
        Transform deckPoint = GetDeckPoint(slot);
        RectTransform slotRect = slot as RectTransform;

        if (canvas == null || deckPoint == null || slotRect == null)
        {
            Debug.LogError(
                "Canvas, DeckPoint, or slot RectTransform is missing!"
            );

            remainingCards.Add(data);
            reservedSlots.Remove(slot);
            return;
        }

        GameObject card = Instantiate(cardPrefab, canvas.transform, false);

        RectTransform rect = card.GetComponent<RectTransform>();
        CardDisplay display = card.GetComponent<CardDisplay>();
        CardFlip cardFlip = card.GetComponent<CardFlip>();

        if (rect == null || display == null)
        {
            Debug.LogError(
                "Card prefab needs RectTransform and CardDisplay!"
            );

            Destroy(card);
            remainingCards.Add(data);
            reservedSlots.Remove(slot);
            return;
        }

        display.SetCardData(data);

        if (cardFlip != null)
        {
            bool isOpponent = deckPoint == opponentDeckPoint;
            cardFlip.SetFaceDown(isOpponent);
        }

        rect.position = deckPoint.position;
        rect.localScale = movingCardScale;

        StartCoroutine(
            MoveCardToSlot(card, slot, rect)
        );
    }


    private IEnumerator MoveCardToSlot(
        GameObject card,
        Transform slot,
        RectTransform rect)
    {
        Vector3 startPosition = rect.position;
        Vector3 targetPosition = slot.position;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            if (card == null || slot == null)
                yield break;

            elapsed += Time.deltaTime;

            float progress = moveDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / moveDuration);

            rect.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                progress
            );

            yield return null;
        }

        if (card == null || slot == null)
            yield break;

        rect.SetParent(slot, false);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = finalCardScale;

        card.GetComponentInChildren<CardHover>(true)?.RefreshRestPosition();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            slot as RectTransform
        );

        reservedSlots.Remove(slot);
    }
}
