using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Controls the battle screen: health labels, buttons, notices, and popups.</summary>
public class CardGameUI : MonoBehaviour
{
    // ======================================================================
    // Constants
    // ======================================================================

    private const string PlayerMotherboardName = "Player Mobo";
    private const string OpponentMotherboardName = "Opponent Mobo";
    private const string UnknownCardName = "UNKNOWN CARD";
    private const string DefaultComponentDescription =
        "Fights the opposing component in its lane. If it wins, it can damage the opponent's motherboard.";
    private const string SupportUsageHint = "Drag this card onto a friendly component to use it.";
    private const string CommonStatColor = "#D6DCE8";
    private const string UncommonStatColor = "#4DD69A";
    private const string RareStatColor = "#59B8FF";
    private const string EpicStatColor = "#BF8CFF";
    private const string LegendaryStatColor = "#FFD166";
    private const string StunStatusColor = "#FF7777";
    private const string ImmunityStatusColor = "#7CEBFF";

    // ======================================================================
    // Inspector references
    // ======================================================================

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
    [SerializeField] private TMP_Text rerollButtonLabel;
    [SerializeField] private Button tutorialButton;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text tutorialBody;
    [SerializeField] private Button closeTutorialButton;

    // ======================================================================
    // Private state
    // ======================================================================

    private Coroutine noticeCoroutine;
    private bool initialized;
    private bool canUseReroll = true;
    private int maximumRerolls;

    // ======================================================================
    // Unity lifecycle and setup
    // ======================================================================

    private void LateUpdate()
    {
        KeepTutorialOnTop();
    }

    public void Initialize(BattleTurnManager turnManager)
    {
        if (initialized)
            return;

        // Scene UI controls are wired once the battle manager initializes.
        if (turnManager != null)
        {
            BindButton(endTurnButton, turnManager.EndPlayerTurn);
            BindButton(rerollButton, turnManager.RerollHand);
            maximumRerolls = turnManager.MaximumRerolls;
        }

        BindButton(closeDetailsButton, HideCardDetails);
        BindButton(tutorialButton, ShowTutorial);
        BindButton(closeTutorialButton, HideTutorial);

        ConfigureTextToFit(detailTitle, 12f);
        ConfigureTextToFit(detailBody, 11f);
        if (detailBody != null)
            detailBody.richText = true;

        TMP_Text endTurnLabel = endTurnButton != null
            ? endTurnButton.GetComponentInChildren<TMP_Text>(true)
            : null;
        if (endTurnLabel != null)
        {
            endTurnLabel.text = "END TURN";
            ConfigureTextToFit(endTurnLabel, 14f);
        }

        SetActive(noticePanel, false);
        HideCardDetails();

        // Keep the board interactive when a match starts. Players can open
        // the tutorial at any time with its button.
        HideTutorial();

        SetRerolls(maximumRerolls, canUseReroll);
        initialized = true;
    }

    // Removing first prevents the same listener from being added twice.
    private static void BindButton(Button button, UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    // ======================================================================
    // Health and turn controls
    // ======================================================================

    public void SetMotherboardHealth(int playerHealth, int playerMax, int opponentHealth, int opponentMax)
    {
        SetText(playerMotherboardNameText, PlayerMotherboardName);
        SetText(playerMotherboardHealthText, playerHealth.ToString());
        SetText(opponentMotherboardNameText, OpponentMotherboardName);
        SetText(opponentMotherboardHealthText, opponentHealth.ToString());
    }

    public void SetCanEndTurn(bool canEndTurn)
    {
        SetInteractable(endTurnButton, canEndTurn);

        canUseReroll = canEndTurn;
        SetInteractable(rerollButton, canUseReroll);
    }

    public void SetRerolls(int remaining, bool canReroll)
    {
        canUseReroll = canReroll;
        int displayedRemaining = Mathf.Clamp(remaining, 0, maximumRerolls);
        SetText(
            rerollButtonLabel,
            $"REROLL ({displayedRemaining}/{maximumRerolls})");
        SetInteractable(rerollButton, canUseReroll && displayedRemaining > 0);
    }

    // ======================================================================
    // Tutorial
    // ======================================================================

    public void ShowTutorial()
    {
        SetActive(tutorialPanel, true);
    }

    public void HideTutorial()
    {
        SetActive(tutorialPanel, false);
    }

    private void KeepTutorialOnTop()
    {
        if (tutorialPanel == null || !tutorialPanel.activeInHierarchy)
            return;

        Transform panel = tutorialPanel.transform;
        if (panel.parent != null && panel.GetSiblingIndex() != panel.parent.childCount - 1)
            panel.SetAsLastSibling();
    }

    // ======================================================================
    // Notices
    // ======================================================================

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

    /// <summary>Shows a match result until a new match is started.</summary>
    public void ShowPersistentNotice(string message, Color color)
    {
        if (noticePanel == null || noticeText == null)
            return;

        if (noticeCoroutine != null)
        {
            StopCoroutine(noticeCoroutine);
            noticeCoroutine = null;
        }

        noticeText.text = message;
        noticeText.color = color;
        SetActive(noticePanel, true);
        noticePanel.transform.SetAsLastSibling();
    }

    private IEnumerator HideNoticeAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        SetActive(noticePanel, false);
        noticeCoroutine = null;
    }

    // ======================================================================
    // Card details popup
    // ======================================================================

    public void ShowCardDetails(CardDisplay display, bool isOpponentCard = false)
    {
        if (detailPanel == null || detailTitle == null || detailBody == null ||
            display == null || display.Data == null)
            return;

        CardData data = display.Data;

        detailTitle.text = BuildTitle(data, isOpponentCard);
        detailBody.text = data.cardType == CardType.Component
            ? BuildComponentDetails(display)
            : BuildSupportDetails(data);

        detailPanel.SetActive(true);
        detailPanel.transform.SetAsLastSibling();
    }

    public void HideCardDetails()
    {
        SetActive(detailPanel, false);
    }

    private static string BuildTitle(CardData data, bool isOpponentCard)
    {
        string cardName = string.IsNullOrWhiteSpace(data.cardName)
            ? UnknownCardName
            : data.cardName.ToUpperInvariant();

        return isOpponentCard ? $"OPPONENT CARD: {cardName}" : cardName;
    }

    private static string BuildComponentDetails(CardDisplay display)
    {
        CardData data = display.Data;
        string stun = display.IsStunned
            ? ColorText($"{display.StunRounds} round(s)", StunStatusColor)
            : ColorText("None", CommonStatColor);
        string passive = GetPassiveDescription(data);
        string passiveSection = string.IsNullOrEmpty(passive) ? string.Empty : $"PASSIVE: {passive}\n\n";
        string description = TextOrDefault(data.description, DefaultComponentDescription);
        string immunity = display.IsImmune
            ? ColorText($"{display.ImmunityRounds} round(s)", ImmunityStatusColor)
            : ColorText("None", CommonStatColor);
        string rarityKey =
            "RARITY: " +
            ColorText("COMMON", CommonStatColor) + " " +
            ColorText("UNCOMMON", UncommonStatColor) + " " +
            ColorText("RARE", RareStatColor) + " " +
            ColorText("EPIC", EpicStatColor) + " " +
            ColorText("LEGENDARY", LegendaryStatColor);
        string supportHistory = BuildSupportHistory(display);
        string passiveGains = BuildPassiveGains(display);

        return "COMPONENT\n\n" +
               $"Attack: {FormatStatValue(display.CurrentAttack)}\n" +
               $"Defense: {FormatStatValue(display.CurrentDefense)}\n" +
               $"Health: {FormatStatValue(display.CurrentHealth)} / {FormatStatValue(display.CurrentMaxHealth)}\n" +
               $"Speed: {FormatStatValue(display.CurrentSpeed)}\n" +
               $"Pierce: {FormatStatValue(display.CurrentPierce)}\n" +
               $"Shield: {FormatStatValue(display.CurrentShield)}\n" +
               $"Stun: {stun}\n" +
               $"Immunity: {immunity}\n" +
               rarityKey + "\n\n" +
               supportHistory +
               passiveGains +
               passiveSection +
               description;
    }

    private static string BuildSupportHistory(CardDisplay display)
    {
        if (display == null)
            return string.Empty;

        List<string> gains = new List<string>();

        if (display.SupportAttackBonus > 0)
            gains.Add($"Attack +{FormatStatValue(display.SupportAttackBonus)}");
        if (display.SupportDefenseBonus > 0)
            gains.Add($"Defense +{FormatStatValue(display.SupportDefenseBonus)}");
        if (display.SupportSpeedBonus > 0)
            gains.Add($"Speed +{FormatStatValue(display.SupportSpeedBonus)}");
        if (display.SupportShieldAdded > 0)
            gains.Add($"Shield +{FormatStatValue(display.SupportShieldAdded)}");
        if (display.SupportHealthRestored > 0)
            gains.Add($"Health restored +{FormatStatValue(display.SupportHealthRestored)}");

        if (display.SupportCardsUsed.Count == 0 && gains.Count == 0)
            return string.Empty;

        string cardsUsed = display.SupportCardsUsed.Count > 0
            ? string.Join(", ", display.SupportCardsUsed)
            : "Support card";
        string gainsText = gains.Count > 0
            ? string.Join("  •  ", gains)
            : "No stat gain";

        return "SUPPORT USED: " + ColorText(cardsUsed, "#A3E2FF") + "\n" +
               "SUPPORT GAINS: " + gainsText + "\n\n";
    }

    private static string BuildPassiveGains(CardDisplay display)
    {
        List<string> gains = new List<string>();
        AddPassiveChange(gains, "Attack", display.PassiveAttackChange);
        AddPassiveChange(gains, "Defense", display.PassiveDefenseChange);
        AddPassiveChange(gains, "Max health", display.PassiveMaxHealthChange);
        AddPassiveChange(gains, "Speed", display.PassiveSpeedChange);
        AddPassiveChange(gains, "Shield", display.PassiveShieldChange);
        AddPassiveChange(gains, "Pierce", display.PassivePierceChange);
        AddPassiveChange(gains, "Health restored", display.PassiveHealthRestored);

        if (gains.Count == 0)
            return string.Empty;

        return "PASSIVE GAINS: " + string.Join("  •  ", gains) + "\n\n";
    }

    private static void AddPassiveChange(
        List<string> gains,
        string statName,
        int amount)
    {
        if (amount == 0)
            return;

        string sign = amount > 0 ? "+" : "−";
        int absoluteAmount = Mathf.Abs(amount);
        string value = ColorText(
            sign + absoluteAmount,
            GetStatRarityColor(absoluteAmount));

        gains.Add($"{statName} {value}");
    }

    private static string FormatStatValue(int value)
    {
        return ColorText(value.ToString(), GetStatRarityColor(value));
    }

    private static string GetStatRarityColor(int value)
    {
        return value switch
        {
            <= 2 => CommonStatColor,
            <= 4 => UncommonStatColor,
            <= 6 => RareStatColor,
            <= 9 => EpicStatColor,
            _ => LegendaryStatColor
        };
    }

    private static string ColorText(string text, string color)
    {
        return $"<color={color}>{text}</color>";
    }

    private static string BuildSupportDetails(CardData data)
    {
        string ability = TextOrDefault(data.description, DescribeSupport(data));
        return $"SUPPORT\n\n{ability}\n\n{SupportUsageHint}";
    }

    // ======================================================================
    // Ability descriptions
    // ======================================================================

    private static string GetPassiveDescription(CardData data)
    {
        if (!string.IsNullOrWhiteSpace(data.passiveDescription))
            return data.passiveDescription;

        return data.componentPassive switch
        {
            ComponentPassive.RamFirewall => "Reduce incoming damage by 2.",
            ComponentPassive.CpuTurbo => "Gain 2 attack during combat.",
            ComponentPassive.GpuOverdrive => "Deal 2 extra damage on direct motherboard attacks.",
            ComponentPassive.CpuPierce => $"Pierce {data.pierce}: ignore that much of the target's defense.",
            ComponentPassive.GpuTeamBoost => "On deployment, current friendly components gain 6 attack. The GPU gains 3 Pierce and 2 speed. This bonus cannot stack.",
            ComponentPassive.PsuPower => "On deployment, friendly components gain 6 maximum health and 5 shield. This bonus cannot stack.",
            ComponentPassive.RamSpeed => "While deployed, all friendly components gain 4 speed.",
            ComponentPassive.NetworkCard => "When hit by an attack, stun the attacker for 1 round and heal the lowest-health friendly component by 2.",
            ComponentPassive.Hdd => "On deployment, gain 5 maximum health and 12 shield, and remove 5 shield from the opposing component in this lane. The first attack hit grants immunity for the next round.",
            ComponentPassive.Ssd => "On deployment, gain 5 attack and 10 speed. Each attack adds 2 attack, up to 10 stacks.",
            _ => string.Empty
        };
    }

    private static string DescribeSupport(CardData data)
    {
        return data.supportEffect switch
        {
            SupportEffect.Heal => $"Restore up to {data.supportAmount} health.",
            SupportEffect.AttackBuff => $"Add {data.supportAmount} attack for the rest of the game.",
            SupportEffect.DefenseBuff => $"Add {data.supportAmount} defense for the rest of the game.",
            SupportEffect.HealAndBuff => "Restore health and increase attack.",
            SupportEffect.SpeedBuff => $"Add {data.supportAmount} speed for the rest of the game.",
            SupportEffect.Stun => $"Stun an opposing component for {data.supportAmount} battle round(s).",
            SupportEffect.Shield => $"Add {data.supportAmount} shield. Shield absorbs damage before health.",
            _ => "No ability assigned."
        };
    }

    // ======================================================================
    // Safe UI helpers (do nothing if a reference is not assigned)
    // ======================================================================

    private static void SetText(TMP_Text label, string value)
    {
        if (label != null)
            label.text = value;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null)
            target.SetActive(active);
    }

    private static void SetInteractable(Button button, bool interactable)
    {
        if (button != null)
            button.interactable = interactable;
    }

    private static void ConfigureTextToFit(TMP_Text text, float minimumSize)
    {
        if (text == null)
            return;

        text.textWrappingMode = TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Min(minimumSize, text.fontSize);
        text.fontSizeMax = text.fontSize;
    }

    private static string TextOrDefault(string text, string fallback)
    {
        return string.IsNullOrWhiteSpace(text) ? fallback : text;
    }
}
