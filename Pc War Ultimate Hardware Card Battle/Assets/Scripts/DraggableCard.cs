
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableCard : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Card Input")]
    [Tooltip("Image used to disable pointer blocking while this card is dragged.")]
    [SerializeField] private Image cardImage;

    [HideInInspector] public Transform parentAfterDrag;

    private RectTransform rect;
    private readonly List<GraphicRaycastState> graphicRaycastStates =
        new List<GraphicRaycastState>();
    private bool isDragging;
    private Transform originalParent;

    private struct GraphicRaycastState
    {
        public Graphic graphic;
        public bool wasRaycastTarget;
    }

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        CardSlot slot = transform.parent != null
            ? transform.parent.GetComponent<CardSlot>()
            : null;

        if (slot == null || !slot.isPlayerSlot)
        {
            isDragging = false;
            return;
        }

        BattleTurnManager manager = BattleTurnManager.Instance;
        if (manager != null && !manager.CanStartDrag(this, slot))
        {
            isDragging = false;
            return;
        }

        isDragging = true;
        CardDragState.IsDragging = true;

        GetComponentInChildren<CardHover>()?.StartDragging();

        originalParent = transform.parent;
        parentAfterDrag = originalParent;

        transform.SetParent(transform.root);
        transform.SetAsLastSibling();

        SetCardRaycastTargets(false);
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

        Transform destination = parentAfterDrag;
        transform.SetParent(destination, false);
        rect.anchoredPosition = Vector2.zero;

        SetCardRaycastTargets(true);

        GetComponentInChildren<CardHover>()?.StopDragging();

        isDragging = false;
        CardDragState.IsDragging = false;

        CardSlot destinationSlot = destination != null
            ? destination.GetComponent<CardSlot>()
            : null;

        if (destination != originalParent && destinationSlot != null)
        {
            BattleTurnManager.Instance?.NotifyPlayerPlayedCard(
                this, destinationSlot, originalParent);
        }

        originalParent = null;
    }

    private void SetCardRaycastTargets(bool restoreOriginalSettings)
    {
        if (!restoreOriginalSettings)
        {
            graphicRaycastStates.Clear();
            Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
            foreach (Graphic graphic in graphics)
            {
                if (graphic == null)
                    continue;

                graphicRaycastStates.Add(new GraphicRaycastState
                {
                    graphic = graphic,
                    wasRaycastTarget = graphic.raycastTarget
                });
                graphic.raycastTarget = false;
            }

            // Some card prefabs assign the input image outside the visible
            // card hierarchy. Keep that reference disabled during the drag too.
            if (cardImage != null &&
                System.Array.IndexOf(graphics, cardImage) < 0)
            {
                graphicRaycastStates.Add(new GraphicRaycastState
                {
                    graphic = cardImage,
                    wasRaycastTarget = cardImage.raycastTarget
                });
                cardImage.raycastTarget = false;
            }

            return;
        }

        foreach (GraphicRaycastState state in graphicRaycastStates)
        {
            if (state.graphic != null)
                state.graphic.raycastTarget = state.wasRaycastTarget;
        }

        graphicRaycastStates.Clear();
    }

    private void OnDisable()
    {
        if (graphicRaycastStates.Count > 0)
            SetCardRaycastTargets(true);

        if (isDragging)
            CardDragState.IsDragging = false;

        isDragging = false;
        originalParent = null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || isDragging)
            return;

        CardDisplay display = GetComponentInChildren<CardDisplay>(true);
        if (display == null || display.Data == null)
            return;

        CardSlot slot = GetComponentInParent<CardSlot>();
        BattleTurnManager manager = BattleTurnManager.Instance;

        // Opponent hand slots are face-down and must not reveal card details.
        // Only show an opponent card's details after it reaches a battle lane.
        if (slot != null && !slot.isPlayerSlot)
        {
            if (manager != null &&
                manager.IsOpponentBattleSlot(slot.transform))
            {
                manager.ShowCardDetails(display, true);
            }

            return;
        }

        manager?.ShowCardDetails(display);
    }
}
