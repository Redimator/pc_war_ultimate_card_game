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
    [SerializeField] private Button cardInfoTabButton;
    [SerializeField] private Button cardEffectsTabButton;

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
    private string cardInfoText = string.Empty;
    private string cardEffectsText = string.Empty;
    private bool showingEffectsTab;

#if UNITY_EDITOR
    private static bool buildingDetailTabs;

    private void OnValidate()
    {
        if (Application.isPlaying || detailPanel == null || buildingDetailTabs)
            return;

        UnityEditor.EditorApplication.delayCall += EnsureDetailTabsInScene;
    }

    private void EnsureDetailTabsInScene()
    {
        if (this == null || detailPanel == null || Application.isPlaying ||
            buildingDetailTabs)
        {
            return;
        }

        buildingDetailTabs = true;
        CreateDetailTabIfMissing("CardInfoTab", "INFO");
        CreateDetailTabIfMissing("CardEffectsTab", "EFFECTS");
        LayoutDetailContentForTabs();
        SetDetailTabSelected(cardInfoTabButton, true);
        SetDetailTabSelected(cardEffectsTabButton, false);
        buildingDetailTabs = false;

        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.EditorUtility.SetDirty(detailPanel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            detailPanel.scene);
    }

    private bool CreateDetailTabIfMissing(string tabName, string label)
    {
        Transform existing = detailPanel.transform.Find(tabName);
        if (existing != null)
            return false;

        Button tab = CreateDetailTab(detailPanel.transform, tabName, label);
        if (tabName == "CardInfoTab")
            cardInfoTabButton = tab;
        else
            cardEffectsTabButton = tab;

        return true;
    }
#endif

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

        EnsureDetailTabs();
        BindButton(cardInfoTabButton, ShowCardInfoTab);
        BindButton(cardEffectsTabButton, ShowCardEffectsTab);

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
        cardInfoText = data.cardType == CardType.Component
            ? BuildComponentInfo(display)
            : BuildSupportDetails(data);
        cardEffectsText = data.cardType == CardType.Component
            ? BuildComponentEffects(display)
            : string.Empty;

        ShowCardInfoTab();

        detailPanel.SetActive(true);
        detailPanel.transform.SetAsLastSibling();
    }

    public void HideCardDetails()
    {
        SetActive(detailPanel, false);
        cardInfoText = string.Empty;
        cardEffectsText = string.Empty;
    }

    public void ShowCardInfoTab()
    {
        showingEffectsTab = false;
        SetText(detailBody, cardInfoText);
        UpdateDetailTabStyles();
    }

    public void ShowCardEffectsTab()
    {
        showingEffectsTab = true;
        SetText(
            detailBody,
            string.IsNullOrWhiteSpace(cardEffectsText)
                ? "No passive gains or support cards used yet."
                : cardEffectsText);
        UpdateDetailTabStyles();
    }

    private void UpdateDetailTabStyles()
    {
        SetDetailTabSelected(cardInfoTabButton, !showingEffectsTab);
        SetDetailTabSelected(cardEffectsTabButton, showingEffectsTab);
    }

    private static void SetDetailTabSelected(Button button, bool selected)
    {
        if (button == null)
            return;

        Color panelColor = new Color(0.11320752f, 0.11320752f, 0.11320752f, 0.97f);
        if (button.targetGraphic is Image background)
            background.color = panelColor;

        // Keep the Image's charcoal tint intact; a white button tint prevents
        // Unity's transition colors from darkening the background further.
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        button.colors = colors;
    }

    private void EnsureDetailTabs()
    {
        if (detailPanel == null)
            return;

        if (cardInfoTabButton == null)
        {
            Transform tab = detailPanel.transform.Find("CardInfoTab");
            if (tab != null)
                cardInfoTabButton = tab.GetComponent<Button>();
        }

        if (cardEffectsTabButton == null)
        {
            Transform tab = detailPanel.transform.Find("CardEffectsTab");
            if (tab != null)
                cardEffectsTabButton = tab.GetComponent<Button>();
        }

        if (cardInfoTabButton == null)
            cardInfoTabButton = CreateDetailTab(
                detailPanel.transform, "CardInfoTab", "INFO");
        if (cardEffectsTabButton == null)
            cardEffectsTabButton = CreateDetailTab(
                detailPanel.transform, "CardEffectsTab", "EFFECTS");

        LayoutDetailContentForTabs();
    }

    private void LayoutDetailContentForTabs()
    {
        SetDetailContentRect(detailTitle, 22f, -22f);
        SetDetailContentRect(detailBody, 22f, -22f);
    }

    private static void SetDetailContentRect(
        TMP_Text text,
        float leftPadding,
        float widthInset)
    {
        if (text == null || !(text.transform is RectTransform rect))
            return;

        rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
        rect.anchorMax = new Vector2(1f, rect.anchorMax.y);
        rect.offsetMin = new Vector2(leftPadding, rect.offsetMin.y);
        rect.offsetMax = new Vector2(widthInset, rect.offsetMax.y);
    }

    private static Button CreateDetailTab(
        Transform parent,
        string objectName,
        string label)
    {
        GameObject tabObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));
        tabObject.layer = parent.gameObject.layer;
        tabObject.transform.SetParent(parent, false);

        RectTransform tabRect = tabObject.GetComponent<RectTransform>();
        tabRect.anchorMin = new Vector2(0f, 0.5f);
        tabRect.anchorMax = new Vector2(0f, 0.5f);
        tabRect.pivot = new Vector2(0f, 0.5f);
        tabRect.sizeDelta = new Vector2(58f, 102f);
        tabRect.anchoredPosition = new Vector2(
            8f,
            label == "INFO" ? 58f : -54f);

        Image image = tabObject.GetComponent<Image>();
        image.color = new Color(0.11320752f, 0.11320752f, 0.11320752f, 0.97f);
        image.raycastTarget = true;

        Button button = tabObject.GetComponent<Button>();
        button.targetGraphic = image;

        GameObject labelObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        labelObject.layer = parent.gameObject.layer;
        labelObject.transform.SetParent(tabObject.transform, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(2f, 4f);
        labelRect.offsetMax = new Vector2(-2f, -4f);

        TextMeshProUGUI tabLabel = labelObject.GetComponent<TextMeshProUGUI>();
        tabLabel.font = TMP_Settings.defaultFontAsset;
        tabLabel.text = label;
        tabLabel.fontSize = 14f;
        tabLabel.fontSizeMin = 10f;
        tabLabel.fontSizeMax = 14f;
        tabLabel.enableAutoSizing = true;
        tabLabel.textWrappingMode = TextWrappingModes.Normal;
        tabLabel.alignment = TextAlignmentOptions.Center;
        tabLabel.color = Color.white;
        tabLabel.raycastTarget = false;

        return button;
    }

    private static string BuildTitle(CardData data, bool isOpponentCard)
    {
        string cardName = string.IsNullOrWhiteSpace(data.cardName)
            ? UnknownCardName
            : data.cardName.ToUpperInvariant();

        return isOpponentCard ? $"OPPONENT CARD: {cardName}" : cardName;
    }

    private static string BuildComponentInfo(CardDisplay display)
    {
        CardData data = display.Data;
        string stun = display.IsStunned
            ? ColorText($"{display.StunRounds} round(s)", StunStatusColor)
            : ColorText("None", CommonStatColor);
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
        return $"COMPONENT • {data.brand} • STAR {display.StarLevel}/{CardDisplay.MaximumStarLevel}\n\n" +
               $"Attack: {FormatStatValue(display.CurrentAttack)}\n" +
               $"Defense: {FormatStatValue(display.CurrentDefense)}\n" +
               $"Health: {FormatStatValue(display.CurrentHealth)} / {FormatStatValue(display.CurrentMaxHealth)}\n" +
               $"Speed: {FormatStatValue(display.CurrentSpeed)}\n" +
               $"Pierce: {FormatStatValue(display.CurrentPierce)}\n" +
               $"Shield: {FormatStatValue(display.CurrentShield)}\n" +
               $"Stun: {stun}\n" +
               $"Immunity: {immunity}\n" +
               rarityKey + "\n\n" +
               description;
    }

    private static string BuildComponentEffects(CardDisplay display)
    {
        string supportHistory = BuildSupportHistory(display);
        string passiveGains = BuildPassiveGains(display);
        string passiveName = GetPassiveName(display.Data);
        string passive = GetPassiveDescription(display.Data);
        string passiveHeading = string.IsNullOrWhiteSpace(passiveName)
            ? "PASSIVE"
            : ColorText($"PASSIVE: {passiveName}", "#8FE6A8");
        string passiveSection = string.IsNullOrEmpty(passiveName) &&
                                string.IsNullOrEmpty(passive)
            ? string.Empty
            : passiveHeading +
              (string.IsNullOrEmpty(passive) ? "\n\n" : $"\n{passive}\n\n");
        string effects = supportHistory + passiveGains + passiveSection;

        return string.IsNullOrWhiteSpace(effects)
            ? "No passive gains or support cards used yet."
            : effects.TrimEnd();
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

    private static string GetPassiveName(CardData data)
    {
        if (!string.IsNullOrWhiteSpace(data.passiveName))
            return data.passiveName.Trim();

        if (data.passiveEffects != null && data.passiveEffects.Count > 0)
            return "Component Passive";

        return data.pierce > 0 ? "Piercing Strike" : string.Empty;
    }

    private static string GetPassiveDescription(CardData data)
    {
        if (!string.IsNullOrWhiteSpace(data.passiveDescription))
            return data.passiveDescription;

        if (data.passiveEffects != null && data.passiveEffects.Count > 0)
        {
            List<string> ruleDescriptions = new List<string>();
            foreach (PassiveEffectData effect in data.passiveEffects)
            {
                if (effect != null && effect.amount > 0)
                    ruleDescriptions.Add(DescribePassiveEffect(effect));
            }

            if (ruleDescriptions.Count > 0)
            {
                string description = string.Join("\n", ruleDescriptions);
                if (data.passiveStackLimit > 0 &&
                    !string.IsNullOrWhiteSpace(data.passiveStackGroup))
                {
                    string sourceWord =
                        data.passiveStackLimit == 1 ? "card" : "cards";
                    description +=
                        $"\nOnly {data.passiveStackLimit} {sourceWord} with this passive can be active at once.";
                }

                return description;
            }
        }

        return data.pierce > 0
            ? $"Pierce {data.pierce}: ignore up to this much of the target's defense when attacking."
            : string.Empty;
    }

    private static string DescribePassiveEffect(PassiveEffectData effect)
    {
        string trigger = effect.trigger switch
        {
            PassiveTrigger.WhileDeployed => "While deployed",
            PassiveTrigger.WhenHit => "When hit",
            PassiveTrigger.AfterAttack => "After attacking",
            _ => "When active"
        };

        string target = effect.target switch
        {
            PassiveTarget.Self => "this component",
            PassiveTarget.FriendlyTeam => "all friendly components",
            PassiveTarget.SameLaneOpponent => "the opposing component in this lane",
            PassiveTarget.Opponent => "the opposing component",
            PassiveTarget.LowestHealthFriendly => "the lowest-health friendly component",
            _ => "the target"
        };

        string action = effect.action switch
        {
            PassiveAction.AddAttack => $"grant {effect.amount} attack to {target}",
            PassiveAction.AddDefense => $"grant {effect.amount} defense to {target}",
            PassiveAction.AddMaxHealth => $"grant {effect.amount} maximum health to {target}",
            PassiveAction.AddSpeed => $"grant {effect.amount} speed to {target}",
            PassiveAction.AddPierce => $"grant {effect.amount} pierce to {target}",
            PassiveAction.AddShield => $"grant {effect.amount} shield to {target}",
            PassiveAction.ReduceShield => $"remove {effect.amount} shield from {target}",
            PassiveAction.Heal => $"restore {effect.amount} health to {target}",
            PassiveAction.Stun => $"stun {target} for {effect.amount} round(s)",
            PassiveAction.GrantImmunity => $"grant {target} immunity for {effect.amount} round(s)",
            _ => "be affected"
        };

        string rule = $"{trigger}, {action}.";

        if (effect.maxActivations > 0)
            rule += $" Up to {effect.maxActivations} time(s).";

        return rule;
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
