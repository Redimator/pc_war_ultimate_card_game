using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Raises the full player hand while the pointer is over its area.</summary>
public class PlayerHandHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hand Hover")]
    [SerializeField, Min(0f)] private float hoverHeight = 200f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 8f;

    private RectTransform handRect;
    private Vector2 restPosition;
    private Coroutine moveCoroutine;
    private bool isDealing;
    private bool pointerInside;

    private void Awake()
    {
        handRect = GetComponent<RectTransform>();
        if (handRect != null)
            restPosition = handRect.anchoredPosition;
    }

    public void BeginDealing()
    {
        isDealing = true;
        UpdateHandPosition();
    }

    public void EndDealing()
    {
        isDealing = false;
        UpdateHandPosition();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        UpdateHandPosition();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        UpdateHandPosition();
    }

    private void UpdateHandPosition()
    {
        if (handRect == null)
            return;

        Vector2 target = isDealing || pointerInside
            ? restPosition + Vector2.up * hoverHeight
            : restPosition;

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(MoveHand(target));
    }

    private IEnumerator MoveHand(Vector2 targetPosition)
    {
        while ((handRect.anchoredPosition - targetPosition).sqrMagnitude > 0.25f)
        {
            handRect.anchoredPosition = Vector2.MoveTowards(
                handRect.anchoredPosition,
                targetPosition,
                moveSpeed * 100f * Time.unscaledDeltaTime);
            yield return null;
        }

        handRect.anchoredPosition = targetPosition;
        moveCoroutine = null;
    }

    private void OnDisable()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }

        if (handRect != null)
            handRect.anchoredPosition = restPosition;

        pointerInside = false;
        isDealing = false;
    }
}
