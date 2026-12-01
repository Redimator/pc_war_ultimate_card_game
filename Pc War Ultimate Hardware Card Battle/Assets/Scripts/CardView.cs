
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardView : MonoBehaviour, IPointerClickHandler, IDropHandler
{
    public Image artworkImage;
    public TMP_Text nameText;
    public TMP_Text hpText;
    public TMP_Text damageText;
    public TMP_Text defenseText;
    public Image supportIcon;

    public CardData data;
    public GameManager manager;
    public BoardSlot currentSlot;

    public bool isPlayer;
    public bool inHand;
    public bool hasAttacked;
    public bool dropAccepted;

    public int currentHP;
    public int damageModifier;
    public int defenseModifier;

    public void Setup(CardData cardData, bool player, GameManager game)
    {
        data = cardData;
        isPlayer = player;
        manager = game;
        inHand = true;

        currentHP = data.maxHP;
        damageModifier = 0;
        defenseModifier = 0;

        if (artworkImage != null)
            artworkImage.sprite = data.artwork;

        nameText.text = data.cardName;

        if (supportIcon != null)
            supportIcon.gameObject.SetActive(false);

        RefreshStats();
    }

    public void RefreshStats()
    {
        hpText.text = data.cardType == CardType.Hardware
            ? currentHP.ToString()
            : "";

        damageText.text = data.cardType == CardType.Hardware
            ? (data.damage + damageModifier).ToString()
            : "";

        defenseText.text = data.cardType == CardType.Hardware
            ? (data.defense + defenseModifier).ToString()
            : "";
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null)
            manager.HandleCardClick(this);
    }

    public void OnDrop(PointerEventData eventData)
    {
        CardView draggedCard = eventData.pointerDrag
            ? eventData.pointerDrag.GetComponent<CardView>()
            : null;

        if (draggedCard == null || manager == null)
            return;

        if (draggedCard.data.cardType != CardType.Hardware)
        {
            if (manager.TryApplySupport(draggedCard, this))
                draggedCard.dropAccepted = true;
        }
    }
}
