using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CardGameUI : MonoBehaviour
{
    [Header("Motherboard Health Labels")]
    [FormerlySerializedAs("playerCoreNameText")]
    [SerializeField] private TMP_Text playerMotherboardNameText;
    [FormerlySerializedAs("playerCoreHealthText")]
    [SerializeField] private TMP_Text playerMotherboardHealthText;
    [FormerlySerializedAs("opponentCoreNameText")]
    [SerializeField] private TMP_Text opponentMotherboardNameText;
    [FormerlySerializedAs("opponentCoreHealthText")]
    [SerializeField] private TMP_Text opponentMotherboardHealthText;

    [Header("Turn Controls")]
    [SerializeField] private Button endTurnButton;

    [Header("Turn Notification")]
    [SerializeField] private GameObject noticePanel;
    [SerializeField] private TMP_Text noticeText;

    [Header("Card Details Popup")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private TMP_Text detailTitle;
    [SerializeField] private TMP_Text detailBody;
    [SerializeField] private Button closeDetailsButton;

    [Header("Player Tools")]
    [SerializeField] private Button rerollButton;
    [SerializeField] private Button tutorialButton;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text tutorialBody;
    [SerializeField] private Button closeTutorialButton;

    private Coroutine noticeCoroutine;
    private bool initialized;
    [SerializeField] private TMP_Text rerollButtonLabel;
    private bool canUseReroll = true;

    private void LateUpdate()
    {
        if (tutorialPanel == null || !tutorialPanel.activeInHierarchy)
            return;

        Transform panelParent = tutorialPanel.transform.parent;
        if (panelParent != null && tutorialPanel.transform.GetSiblingIndex() != panelParent.childCount - 1)
            tutorialPanel.transform.SetAsLastSibling();
    }

    public void Initialize(BattleTurnManager turnManager)
    {
        if (initialized)
            return;

        if (endTurnButton != null && turnManager != null)
        {
            endTurnButton.onClick.RemoveListener(turnManager.EndPlayerTurn);
            endTurnButton.onClick.AddListener(turnManager.EndPlayerTurn);
        }

        if (closeDetailsButton != null)
        {
            closeDetailsButton.onClick.RemoveListener(HideCardDetails);
            closeDetailsButton.onClick.AddListener(HideCardDetails);
        }

        if (rerollButton != null && turnManager != null)
        {
            rerollButton.onClick.RemoveListener(turnManager.RerollHand);
            rerollButton.onClick.AddListener(turnManager.RerollHand);
        }

        tutorialButton?.onClick.RemoveListener(ShowTutorial);
        tutorialButton?.onClick.AddListener(ShowTutorial);
        closeTutorialButton?.onClick.RemoveListener(HideTutorial);
        closeTutorialButton?.onClick.AddListener(HideTutorial);

        // Scene UI controls are wired once the battle manager initializes.
        if (noticePanel != null)
            noticePanel.SetActive(false);
        if (detailPanel != null)
            detailPanel.SetActive(false);

        SetRerolls(2, canUseReroll);
        // Keep the board interactive when a match starts. Players can open
        // the tutorial at any time with its button.
        HideTutorial();

        initialized = true;
    }

    public void SetMotherboardHealth(int playerHealth, int playerMax, int opponentHealth, int opponentMax)
    {
        if (playerMotherboardNameText != null)
            playerMotherboardNameText.text = "PLAYER MOTHERBOARD";
        if (playerMotherboardHealthText != null)
            playerMotherboardHealthText.text = $"{playerHealth} / {playerMax}";
        if (opponentMotherboardNameText != null)
            opponentMotherboardNameText.text = "OPPONENT MOTHERBOARD";
        if (opponentMotherboardHealthText != null)
            opponentMotherboardHealthText.text = $"{opponentHealth} / {opponentMax}";
    }

    public void SetCanEndTurn(bool canEndTurn)
    {
        if (endTurnButton != null)
            endTurnButton.interactable = canEndTurn;

        canUseReroll = canEndTurn;
        if (rerollButton != null)
            rerollButton.interactable = canUseReroll;
    }

    public void SetRerolls(int remaining, bool canReroll)
    {
        canUseReroll = canReroll;
        if (rerollButtonLabel != null)
            rerollButtonLabel.text = $"REROLL ({remaining}/2)";
        if (rerollButton != null)
            rerollButton.interactable = canUseReroll && remaining > 0;
    }

    public void ShowTutorial()
    {
        if (tutorialPanel != null)
            tutorialPanel.SetActive(true);
    }

    public void HideTutorial()
    {
        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);
    }

    public void ShowNotice(string message, Color color, float seconds = 1.8f)
    {
        if (noticePanel == null || noticeText == null)
            return;

        if (noticeCoroutine != null)
            StopCoroutine(noticeCoroutine);

        noticeText.text = message;
        noticeText.color = color;
        noticePanel.SetActive(true);
        noticeCoroutine = StartCoroutine(HideNoticeAfter(seconds));
    }

    public void ShowCardDetails(CardDisplay display, bool isOpponentCard = false)
    {
        if (detailPanel == null || detailTitle == null || detailBody == null ||
            display == null || display.Data == null)
            return;

        CardData data = display.Data;
        string cardName = string.IsNullOrWhiteSpace(data.cardName)
            ? "UNKNOWN CARD"
            : data.cardName.ToUpperInvariant();
        detailTitle.text = isOpponentCard
            ? $"OPPONENT CARD: {cardName}"
            : cardName;

        if (data.cardType == CardType.Component)
        {
            string description = string.IsNullOrWhiteSpace(data.description)
                ? "Fights the opposing component in its lane. If it wins, it can damage the opponent's motherboard."
                : data.description;
            string passive = GetPassiveDescription(data);
            detailBody.text =
                $"COMPONENT\n\n" +
                $"Attack: {display.CurrentAttack}\n" +
                $"Defense: {display.CurrentDefense}\n" +
                $"Health: {display.CurrentHealth} / {data.health}\n" +
                $"Speed: {display.CurrentSpeed}\n" +
                $"Shield: {display.CurrentShield}\n" +
                $"Stun: {(display.IsStunned ? display.StunRounds + " round(s)" : "None")}\n\n" +
                (string.IsNullOrEmpty(passive) ? string.Empty : $"PASSIVE: {passive}\n\n") +
                description;
        }
        else
        {
            string ability = string.IsNullOrWhiteSpace(data.description)
                ? DescribeSupport(data)
                : data.description;
            detailBody.text = $"SUPPORT\n\n{ability}\n\nDrag this card onto a friendly component to use it.";
        }

        detailPanel.SetActive(true);
        detailPanel.transform.SetAsLastSibling();
    }

    private static string GetPassiveDescription(CardData data)
    {
        if (!string.IsNullOrWhiteSpace(data.passiveDescription))
            return data.passiveDescription;

        return data.componentPassive switch
        {
            ComponentPassive.RamFirewall => "Reduce incoming damage by 2.",
            ComponentPassive.CpuTurbo => "Gain 2 attack during combat.",
            ComponentPassive.GpuOverdrive => "Deal 2 extra damage on direct motherboard attacks.",
            _ => string.Empty
        };
    }

    public void HideCardDetails()
    {
        if (detailPanel != null)
            detailPanel.SetActive(false);
    }

    private IEnumerator HideNoticeAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (noticePanel != null)
            noticePanel.SetActive(false);
        noticeCoroutine = null;
    }

    private static string DescribeSupport(CardData data)
    {
        switch (data.supportEffect)
        {
            case SupportEffect.Heal:
                return $"Restore up to {data.supportAmount} health.";
            case SupportEffect.AttackBuff:
                return $"Add {data.supportAmount} attack for the rest of the game.";
            case SupportEffect.DefenseBuff:
                return $"Add {data.supportAmount} defense for the rest of the game.";
            case SupportEffect.HealAndBuff:
                return "Restore health and increase attack.";
            case SupportEffect.SpeedBuff:
                return $"Add {data.supportAmount} speed for the rest of the game.";
            case SupportEffect.Stun:
                return $"Stun an opposing component for {data.supportAmount} battle round(s).";
            case SupportEffect.Shield:
                return $"Add {data.supportAmount} shield. Shield absorbs damage before health.";
            default:
                return "No ability assigned.";
        }
    }

}
