using UnityEngine;
using UnityEngine.EventSystems;

public class CardDragHandler : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    CardView card;
    CanvasGroup canvasGroup;
    Transform originalParent;
    int originalIndex;
    RectTransform rectTransform;
    RectTransform canvasRect;

    void Awake()
    {
        card = GetComponent<CardView>();
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (card == null || !card.inHand)
            return;

        card.dropAccepted = false;

        originalParent = transform.parent;
        originalIndex = transform.GetSiblingIndex();

        Canvas rootCanvas = GetComponentInParent<Canvas>()
            .rootCanvas;

        canvasRect = rootCanvas.transform as RectTransform;

        canvasGroup.blocksRaycasts = false;
        transform.SetParent(rootCanvas.transform, true);
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (card == null || !card.inHand)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint
        );

        rectTransform.localPosition = localPoint;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (card == null)
            return;

        canvasGroup.blocksRaycasts = true;

        if (!card.dropAccepted)
        {
            transform.SetParent(originalParent, false);
            transform.SetSiblingIndex(originalIndex);
        }
    }
}