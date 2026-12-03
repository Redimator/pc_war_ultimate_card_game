
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float hoverHeight = 20f;
    [SerializeField] private float moveSpeed = 10f;

    private RectTransform rect;
    private Vector2 originalPosition;
    private Coroutine moveCoroutine;
    private bool isHovering;
    private bool isDragging;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CardDragState.IsDragging || isDragging)
            return;

        CardSlot slot = GetComponentInParent<CardSlot>();

        if (slot == null || !slot.isPlayerSlot)
            return;

        if (isHovering)
            return;

        isHovering = true;
        originalPosition = rect.anchoredPosition;

        MoveCard(originalPosition + Vector2.up * hoverHeight);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (CardDragState.IsDragging || isDragging)
            return;

        if (!isHovering)
            return;

        isHovering = false;
        MoveCard(originalPosition);
    }

    public void StartDragging()
    {
        isDragging = true;
        isHovering = false;

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        rect.anchoredPosition = originalPosition;
    }

    public void StopDragging()
    {
        isDragging = false;
        originalPosition = rect.anchoredPosition;
    }

    private void MoveCard(Vector2 targetPosition)
    {
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(AnimateCard(targetPosition));
    }

    private IEnumerator AnimateCard(Vector2 targetPosition)
    {
        while (Vector2.Distance(rect.anchoredPosition, targetPosition) > 0.5f)
        {
            rect.anchoredPosition = Vector2.Lerp(
                rect.anchoredPosition,
                targetPosition,
                Time.deltaTime * moveSpeed
            );

            yield return null;
        }

        rect.anchoredPosition = targetPosition;
        moveCoroutine = null;
    }
}
