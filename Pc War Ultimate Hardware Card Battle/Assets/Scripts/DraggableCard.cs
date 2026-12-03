
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableCard : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private Image cardImage;

    [HideInInspector] public Transform parentAfterDrag;

    private RectTransform rect;
    private bool isDragging;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CardSlot slot = transform.parent.GetComponent<CardSlot>();

        if (slot == null || !slot.isPlayerSlot)
        {
            isDragging = false;
            return;
        }

        isDragging = true;
        CardDragState.IsDragging = true;

        GetComponentInChildren<CardHover>()?.StartDragging();

        parentAfterDrag = transform.parent;

        transform.SetParent(transform.root);
        transform.SetAsLastSibling();

        cardImage.raycastTarget = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        rect.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        transform.SetParent(parentAfterDrag, false);
        rect.anchoredPosition = Vector2.zero;

        cardImage.raycastTarget = true;

        GetComponentInChildren<CardHover>()?.StopDragging();

        isDragging = false;
        CardDragState.IsDragging = false;
    }
}
