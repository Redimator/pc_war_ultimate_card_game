
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerHandHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Ownership")]
    [SerializeField] private bool isPlayerHand = true;

    [Header("Player Hand")]
    [SerializeField] private float handHoverHeight = 100f;
    [SerializeField] private float handMoveSpeed = 8f;

    [Header("Individual Card")]
    [SerializeField] private float cardHoverHeight = 50f;
    [SerializeField] private float cardMoveSpeed = 10f;

    private RectTransform rect;
    private Vector2 originalPosition;
    private Coroutine moveCoroutine;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        originalPosition = rect.anchoredPosition;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isPlayerHand)
            return;

        MoveHand(originalPosition + Vector2.up * handHoverHeight);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPlayerHand)
            return;

        MoveHand(originalPosition);
    }

    private void MoveHand(Vector2 targetPosition)
    {
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(AnimateHand(targetPosition));
    }

    private IEnumerator AnimateHand(Vector2 targetPosition)
    {
        while (Vector2.Distance(rect.anchoredPosition, targetPosition) > 0.5f)
        {
            rect.anchoredPosition = Vector2.Lerp(
                rect.anchoredPosition,
                targetPosition,
                Time.deltaTime * handMoveSpeed
            );

            yield return null;
        }

        rect.anchoredPosition = targetPosition;
        moveCoroutine = null;
    }
}
