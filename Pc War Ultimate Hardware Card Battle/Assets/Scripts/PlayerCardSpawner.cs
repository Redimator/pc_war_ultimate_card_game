
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCardSpawner : MonoBehaviour
{
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Transform[] cardSlots;

    [SerializeField] private float spawnDuration = 0.65f;
    [SerializeField] private float startScale = 0.65f;
    [SerializeField] private float dealDelay = 0.8f;
    [SerializeField] private bool testOnStart = true;

    private readonly HashSet<Transform> reservedSlots = new();

    private void Start()
    {
        if (testOnStart)
            SpawnFiveCards();
    }

    public void SpawnCard()
    {
        Canvas.ForceUpdateCanvases();

        Transform slot = FindEmptySlot();

        if (slot == null)
        {
            Debug.Log("No empty player slots!");
            return;
        }

        reservedSlots.Add(slot);
        StartCoroutine(SpawnCardAnimation(slot));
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

    private IEnumerator SpawnCardAnimation(Transform slot)
    {
        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError("PDeckpoint must be inside a Canvas!");
            reservedSlots.Remove(slot);
            yield break;
        }

        Canvas.ForceUpdateCanvases();

        RectTransform slotRect = slot as RectTransform;

        GameObject card = Instantiate(cardPrefab, canvas.transform);

        RectTransform rect = card.GetComponent<RectTransform>();

        if (rect == null || slotRect == null)
        {
            Debug.LogError("Card prefab and slots need RectTransforms!");
            Destroy(card);
            reservedSlots.Remove(slot);
            yield break;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.position = transform.position;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one * startScale;

        Vector3 startPosition = transform.position;
        Vector3 targetPosition = slotRect.position;

        Vector2 startSize = rect.rect.size;
        Vector2 targetSize = slotRect.rect.size;

        rect.SetAsLastSibling();

        float elapsed = 0f;

        while (elapsed < spawnDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / spawnDuration);
            float eased = t * t * (3f - 2f * t);

            rect.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                eased
            );

            rect.sizeDelta = Vector2.Lerp(
                startSize,
                targetSize,
                eased
            );

            rect.localScale = Vector3.one * Mathf.Lerp(
                startScale,
                1f,
                eased
            );

            yield return null;
        }

        Canvas.ForceUpdateCanvases();

        rect.position = slotRect.position;
        rect.sizeDelta = slotRect.rect.size;

        card.transform.SetParent(slot, false);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        rect.sizeDelta = slotRect.rect.size;

        LayoutRebuilder.ForceRebuildLayoutImmediate(slotRect);

        reservedSlots.Remove(slot);
    }

    public void SpawnFiveCards()
    {
        StartCoroutine(DealCardsOneByOne());
    }

    private IEnumerator DealCardsOneByOne()
    {
        for (int i = 0; i < 5; i++)
        {
            SpawnCard();

            yield return new WaitForSeconds(dealDelay);
        }
    }
}
