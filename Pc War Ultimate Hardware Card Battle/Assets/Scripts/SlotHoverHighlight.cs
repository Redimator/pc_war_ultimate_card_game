
using UnityEngine;
using UnityEngine.UI;

public class SlotHoverHighlight : MonoBehaviour
{
    [SerializeField] private Image slotImage;
    [SerializeField] private Sprite emptySlotSprite;
    [SerializeField] private Sprite activeSlotSprite;

    [Header("Active Color")]
    [SerializeField] private Color activeColor = Color.white;

    [Header("Wave Animation")]
    [SerializeField] private float minimumOpacity = 0.3f;
    [SerializeField] private float maximumOpacity = 1f;
    [SerializeField] private float waveSpeed = 2f;
    [SerializeField] private float waveOffset = 1f;

    private CardSlot slot;
    private Color originalColor;
    private int slotIndex;

    private void Awake()
    {
        slot = GetComponent<CardSlot>();

        if (slotImage == null)
            slotImage = GetComponent<Image>();

        if (slotImage != null)
        {
            originalColor = slotImage.color;

            if (emptySlotSprite != null)
                slotImage.sprite = emptySlotSprite;
        }

        slotIndex = transform.GetSiblingIndex();
    }

    private void Update()
    {
        if (slot == null || !slot.isPlayerSlot || slotImage == null)
            return;

        if (CardDragState.IsDragging)
        {
            slotImage.sprite = activeSlotSprite;

            float phase = Time.time * waveSpeed - slotIndex * waveOffset;
            float pulse = (Mathf.Sin(phase) + 1f) / 2f;

            Color color = activeColor;
            color.a = Mathf.Lerp(minimumOpacity, maximumOpacity, pulse);

            slotImage.color = color;
        }
        else
        {
            slotImage.sprite = emptySlotSprite;
            slotImage.color = originalColor;
        }
    }
}
