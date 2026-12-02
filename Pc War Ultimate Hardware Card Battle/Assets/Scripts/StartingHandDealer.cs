
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StartingHandDealer : MonoBehaviour
{
    public Canvas canvas;
    public RectTransform deckPoint;
    public RectTransform[] opponentSlots;
    public RectTransform[] playerSlots;
    public GameObject cardPrefab;
    public Button dealButton;

    private bool hasDealt;

    private string[] cardNames =
    {
        "CPU", "GPU", "RAM", "PSU", "SSD",
        "Motherboard", "Network Card", "Cooling"
    };

    private void Start()
    {
        if (dealButton != null)
            dealButton.onClick.AddListener(DealStartingHands);
    }

    public void DealStartingHands()
    {
        if (hasDealt)
            return;

        hasDealt = true;
        StartCoroutine(DealCards());
    }

    private IEnumerator DealCards()
    {
        int maxCards = Mathf.Min(
            5,
            opponentSlots.Length,
            playerSlots.Length
        );

        for (int i = 0; i < maxCards; i++)
        {
            yield return StartCoroutine(
                DealOneCard(opponentSlots[i])
            );

            yield return new WaitForSeconds(0.02f);

            yield return StartCoroutine(
                DealOneCard(playerSlots[i])
            );

            yield return new WaitForSeconds(0.02f);
        }
    }

    private IEnumerator DealOneCard(RectTransform targetSlot)
    {
        GameObject card = Instantiate(
            cardPrefab,
            targetSlot
        );

        RectTransform cardRect =
            card.GetComponent<RectTransform>();

        CardFace face = card.GetComponent<CardFace>();

        if (face != null)
        {
            string randomName =
                cardNames[Random.Range(0, cardNames.Length)];

            face.SetCardName(randomName);
        }

        Vector3 targetPosition = targetSlot.position;
        Vector3 startPosition = deckPoint.position;

        cardRect.position = startPosition;

        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            float smoothProgress =
                progress * progress * (3f - 2f * progress);

            cardRect.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                smoothProgress
            );

            yield return null;
        }

        cardRect.SetParent(targetSlot, false);
        cardRect.anchorMin = Vector2.zero;
        cardRect.anchorMax = Vector2.one;
        cardRect.offsetMin = Vector2.zero;
        cardRect.offsetMax = Vector2.zero;
        cardRect.localScale = Vector3.one;
        cardRect.localRotation = Quaternion.identity;

        CardSlot slot = targetSlot.GetComponent<CardSlot>();
        DraggableCard draggable = card.GetComponent<DraggableCard>();

        if (slot != null && draggable != null)
            slot.TryPlaceCard(draggable);
    }
}
