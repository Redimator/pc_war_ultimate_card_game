using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Raises one card while the pointer is over its player-side slot.</summary>
public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Motion")]
    [SerializeField, Min(0f)] private float hoverHeight = 20f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 10f;

    private RectTransform rectTransform;
    private Vector2 restPosition;
    private Coroutine moveCoroutine;
    private bool isDragging;
    private bool pointerInside;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
            restPosition = rectTransform.anchoredPosition;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        if (isDragging || CardDragState.IsDragging || !IsInPlayerSlot())
            return;

        MoveTo(restPosition + Vector2.up * hoverHeight);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        if (!isDragging)
            MoveTo(restPosition);
    }

    public void StartDragging()
    {
        isDragging = true;
        pointerInside = false;
        StopMovement();
        if (rectTransform != null)
        {
            // Remove any hover offset before the drag changes the card's parent.
            rectTransform.anchoredPosition = restPosition;
        }
    }

    public void StopDragging()
    {
        isDragging = false;
        if (rectTransform != null)
        {
            restPosition = rectTransform.anchoredPosition;
            if (pointerInside && IsInPlayerSlot())
            {
                MoveTo(restPosition + Vector2.up * hoverHeight);
            }
        }
    }

    /// <summary>Refreshes the resting position after the card is placed in a slot.</summary>
    public void RefreshRestPosition()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (rectTransform == null)
            return;

        StopMovement();
        restPosition = rectTransform.anchoredPosition;
    }

    private bool IsInPlayerSlot()
    {
        CardSlot slot = GetComponentInParent<CardSlot>();
        return slot != null && slot.isPlayerSlot;
    }

    private void MoveTo(Vector2 target)
    {
        if (rectTransform == null)
            return;

        StopMovement();
        moveCoroutine = StartCoroutine(AnimateTo(target));
    }

    private IEnumerator AnimateTo(Vector2 target)
    {
        while ((rectTransform.anchoredPosition - target).sqrMagnitude > 0.25f)
        {
            rectTransform.anchoredPosition = Vector2.MoveTowards(
                rectTransform.anchoredPosition,
                target,
                moveSpeed * 100f * Time.unscaledDeltaTime);
            yield return null;
        }

        rectTransform.anchoredPosition = target;
        moveCoroutine = null;
    }

    private void StopMovement()
    {
        if (moveCoroutine == null)
            return;

        StopCoroutine(moveCoroutine);
        moveCoroutine = null;
    }

    private void OnDisable()
    {
        StopMovement();
        if (rectTransform != null)
            rectTransform.anchoredPosition = restPosition;
        isDragging = false;
        pointerInside = false;
    }
}
