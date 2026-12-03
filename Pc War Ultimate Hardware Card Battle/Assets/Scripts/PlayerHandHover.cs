
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerHandHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float hoverHeight = 100f;
    [SerializeField] private float moveSpeed = 8f;

    private RectTransform rect;
    private Vector2 originalPosition;
    private Coroutine moveCoroutine;

    private bool isDealing;
    private bool pointerInside;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        originalPosition = rect.anchoredPosition;
    }

    public void BeginDealing()
    {
        isDealing = true;
        MoveHand(originalPosition + Vector2.up * hoverHeight);
    }

    public void EndDealing()
    {
        isDealing = false;

        if (!pointerInside)
            MoveHand(originalPosition);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        MoveHand(originalPosition + Vector2.up * hoverHeight);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;

        if (!isDealing)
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
                Time.deltaTime * moveSpeed
            );

            yield return null;
        }

        rect.anchoredPosition = targetPosition;
        moveCoroutine = null;
    }
}
