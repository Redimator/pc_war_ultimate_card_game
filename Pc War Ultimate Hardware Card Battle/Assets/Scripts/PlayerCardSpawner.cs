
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

    private void Start()
    {
        ResetCardPool();

        if (testOnStart)
            SpawnFiveCards();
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
        if (remainingCards.Count == 0)
            ResetCardPool();

        if (remainingCards.Count == 0)
        {
            Debug.LogWarning("No valid CardData assets assigned!");
            return null;
        }

        int index = Random.Range(0, remainingCards.Count);
        CardData data = remainingCards[index];

        remainingCards.RemoveAt(index);

        return data;
    }

    public void SpawnCard()
    {
        Transform slot = FindEmptySlot();

        if (slot == null)
        {
            Debug.LogWarning("No empty hand slots!");
            return;
        }

        CardData data = GetRandomCard();

        if (data == null)
            return;

        reservedSlots.Add(slot);
        SpawnCardInstantly(slot, data);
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

    /// <summary>Replaces every occupied hand card, favoring cards not in the current hand.</summary>
    public bool RerollHand()
    {
        List<Transform> occupiedSlots = new List<Transform>();
        List<CardData> currentHand = new List<CardData>();

        foreach (Transform slot in cardSlots)
        {
            if (slot == null)
                continue;

            DraggableCard card = slot.GetComponentInChildren<DraggableCard>(true);
            CardData data = GetCardData(card);
            if (card == null || data == null)
                continue;

            occupiedSlots.Add(slot);
            if (!currentHand.Contains(data))
                currentHand.Add(data);
            Destroy(card.gameObject);
        }

        if (occupiedSlots.Count == 0)
            return false;

        // Prefer cards outside the current hand so a reroll feels like a fresh draw.
        List<CardData> drawPool = new List<CardData>();
        List<CardData> fallbackPool = new List<CardData>();
        AddCardsToPool(remainingCards, currentHand, drawPool);
        AddCardsToPool(availableCards, currentHand, drawPool);
        AddCardsToPool(currentHand, null, fallbackPool);

        remainingCards.Clear();

        for (int i = 0; i < occupiedSlots.Count; i++)
        {
            if (drawPool.Count == 0)
            {
                if (fallbackPool.Count > 0)
                {
                    drawPool.AddRange(fallbackPool);
                    fallbackPool.Clear();
                }
                else
                {
                    AddCardsToPool(availableCards, null, drawPool);
                }
            }

            int index = Random.Range(0, drawPool.Count);
            CardData replacement = drawPool[index];
            drawPool.RemoveAt(index);
            remainingCards.Remove(replacement);

            Transform slot = occupiedSlots[i];
            reservedSlots.Add(slot);
            SpawnCardInstantly(slot, replacement);
        }

        foreach (CardData remainingCard in drawPool)
        {
            if (remainingCard != null && !remainingCards.Contains(remainingCard))
                remainingCards.Add(remainingCard);
        }
        foreach (CardData remainingCard in fallbackPool)
        {
            if (remainingCard != null && !remainingCards.Contains(remainingCard))
                remainingCards.Add(remainingCard);
        }

        return true;
    }

    private static void AddCardsToPool(List<CardData> source, List<CardData> excluded, List<CardData> pool)
    {
        foreach (CardData data in source)
        {
            if (data == null || (excluded != null && excluded.Contains(data)) || pool.Contains(data))
                continue;

            pool.Add(data);
        }
    }

    private static void AddCardsToPool(CardData[] source, List<CardData> excluded, List<CardData> pool)
    {
        if (source == null)
            return;

        foreach (CardData data in source)
        {
            if (data == null || (excluded != null && excluded.Contains(data)) || pool.Contains(data))
                continue;

            pool.Add(data);
        }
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
        StartCoroutine(DealCardsOneByOne());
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

        if (playerHandHover != null)
            playerHandHover.EndDealing();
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
