
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Owns turn flow, card effects, combat, and motherboard health.</summary>
public class BattleTurnManager : MonoBehaviour
{
    private const float DrawDelay = 0.45f;
    private const float ShortNoticeDuration = 1.5f;
    private const float RewardNoticeDuration = 1.6f;

    private readonly HashSet<CardDisplay> cardsWithDeploymentAuras =
        new HashSet<CardDisplay>();

    private struct DeploymentBonuses
    {
        public int attack;
        public int defense;
        public int maxHealth;
        public int speed;
        public int pierce;
        public int shield;

        public void Add(int attack = 0, int defense = 0,
            int maxHealth = 0, int speed = 0, int pierce = 0,
            int shield = 0)
        {
            this.attack += attack;
            this.defense += defense;
            this.maxHealth += maxHealth;
            this.speed += speed;
            this.pierce += pierce;
            this.shield += shield;
        }
    }

    private static readonly Color PlayerTurnColor =
        new Color(0.45f, 0.9f, 0.65f);

    private static readonly Color OpponentColor =
        new Color(1f, 0.68f, 0.42f);

    private static readonly Color PlayerSupportColor =
        new Color(0.55f, 0.9f, 1f);

    private static readonly Color RerollColor =
        new Color(0.75f, 0.9f, 1f);

    private static readonly Color RewardColor =
        new Color(0.7f, 1f, 0.75f);

    private static readonly Color DefeatColor =
        new Color(1f, 0.5f, 0.45f);

    [Header("Battle Rows")]
    [SerializeField] private Transform playerBattleSlot;
    [SerializeField] private Transform opponentBattleSlot;

    [Header("Opponent")]
    [SerializeField] private OpponentAI opponentAI;

    [Header("Scene UI")]
    [SerializeField] private CardGameUI gameUI;

    [Header("Prototype Rules")]
    [FormerlySerializedAs("startingCoreHealth")]
    [SerializeField, Min(1)] private int startingMotherboardHealth = 30;

    [SerializeField, Min(1)] private int componentPlaysPerTurn = 2;
    [SerializeField, Min(0)] private int supportPlaysPerTurn = 1;
    [SerializeField, Min(0)] private int cardsDrawnPerTurn = 2;
    [SerializeField, Min(0)] private int maximumRerolls = 2;

    [FormerlySerializedAs("corePenaltyForLostComponent")]
    [SerializeField, Min(0)] private int motherboardPenaltyForLostComponent = 2;

    [SerializeField, Min(0f)] private float turnChangeDelay = 0.55f;

    [Header("Combat Presentation")]
    [Tooltip("When enabled, combat pauses after each lane so attacks and damage are easier to follow. Turn off for the original fast resolution.")]
    [SerializeField] private bool animateLaneByLaneCombat = true;
    [Tooltip("How long to show attack and damage feedback before continuing the lane.")]
    [SerializeField, Min(0f)] private float attackDisplayDelay = 0.85f;
    [Tooltip("How long an attacking card takes to lunge toward its opponent.")]
    [SerializeField, Min(0f)] private float attackLungeDuration = 0.2f;
    [Tooltip("How long the defending card reacts to a hit.")]
    [SerializeField, Min(0f)] private float hitReactionDuration = 0.18f;
    [Tooltip("Pause between resolving one lane and moving to the next.")]
    [SerializeField, Min(0f)] private float laneTransitionDelay = 0.45f;

    [Header("Testing")]
    [Tooltip("When enabled, the opponent is defeated after the opening deal so you can preview the Game Over screen.")]
    [SerializeField] private bool forceGameOverForTesting;

    public static BattleTurnManager Instance { get; private set; }

    public bool IsPlayerTurn { get; private set; } = true;
    public bool IsGameOver { get; private set; }

    public bool CanPlayerAct =>
        IsPlayerTurn && !waitingForOpponent &&
        !waitingForOpeningDeal && !waitingForRerollSelection && !IsGameOver;

    public int PlayerMotherboardHealth { get; private set; }
    public int OpponentMotherboardHealth { get; private set; }

    public int PlayerMotherboardMaxHealth => startingMotherboardHealth;
    public int OpponentMotherboardMaxHealth => startingMotherboardHealth;
    public int MaximumRerolls => Mathf.Max(0, maximumRerolls);

    public int ComponentPlaysPerTurn => componentPlaysPerTurn;
    public bool CanPlayComponentFromHand =>
        CanPlayerAct && HasComponentPlaysLeft;

    private PlayerCardSpawner playerSpawner;
    private PlayerCardSpawner opponentSpawner;

    private int playerComponentPlays;
    private int playerSupportPlays;
    private int rerollsRemaining;
    private bool waitingForOpponent;
    private bool waitingForOpeningDeal;
    private bool waitingForRerollSelection;

    private bool HasComponentPlaysLeft =>
        playerComponentPlays < componentPlaysPerTurn;

    private bool HasSupportPlaysLeft =>
        playerSupportPlays < supportPlaysPerTurn;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("More than one BattleTurnManager is active.");
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        FindSceneReferences();
        InitializeBattleState();
        InitializeSceneUI();
        RefreshDeploymentPassives();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void FindSceneReferences()
    {
        if (opponentBattleSlot == null)
        {
            GameObject row = GameObject.Find("OpponentBattleSlot");

            if (row != null)
                opponentBattleSlot = row.transform;
        }

        if (opponentAI == null)
            opponentAI = GetComponent<OpponentAI>();

        FindCardSpawners();
    }

    private void FindCardSpawners()
    {
        PlayerCardSpawner[] spawners =
            FindObjectsByType<PlayerCardSpawner>(FindObjectsSortMode.None);

        foreach (PlayerCardSpawner spawner in spawners)
        {
            if (spawner.IsOpponentSpawner)
                opponentSpawner = spawner;
            else
                playerSpawner = spawner;
        }

        if (playerSpawner == null || opponentSpawner == null)
        {
            Debug.LogWarning(
                "Could not find both player and opponent card spawners.");
        }
    }

    private void InitializeBattleState()
    {
        IsGameOver = false;
        IsPlayerTurn = true;
        waitingForOpponent = false;
        waitingForRerollSelection = false;
        playerComponentPlays = 0;
        playerSupportPlays = 0;
        rerollsRemaining = MaximumRerolls;
        PlayerMotherboardHealth = startingMotherboardHealth;
        OpponentMotherboardHealth = startingMotherboardHealth;
        waitingForOpeningDeal = true;
    }

    public void RestartMatch()
    {
        if (!IsGameOver)
            return;

        StartCoroutine(RestartMatchAfterClearingCards());
    }

    private IEnumerator RestartMatchAfterClearingCards()
    {
        DraggableCard[] cards =
            FindObjectsByType<DraggableCard>(FindObjectsSortMode.None);
        foreach (DraggableCard card in cards)
        {
            if (card != null)
                Destroy(card.gameObject);
        }

        cardsWithDeploymentAuras.Clear();
        gameUI?.ResetForNewMatch();

        // Let Unity finish destroying the old cards before checking hand slots.
        yield return null;

        InitializeBattleState();
        UpdateMotherboardHealthUI();
        RefreshRerollUI();

        if (playerSpawner != null)
            playerSpawner.ResetForNewMatch();
        if (opponentSpawner != null)
            opponentSpawner.ResetForNewMatch();

        StartCoroutine(ShowPlayerTurnNoticeAfterOpeningDeal());
    }

    private void InitializeSceneUI()
    {
        if (gameUI == null)
            gameUI = FindAnyObjectByType<CardGameUI>();

        if (gameUI == null)
        {
            Debug.LogError(
                "BattleTurnManager needs a CardGameUI in the scene.");
            return;
        }

        gameUI.Initialize(this);
        UpdateMotherboardHealthUI();
        gameUI.SetCanEndTurn(false);
        RefreshRerollUI();
        StartCoroutine(ShowPlayerTurnNoticeAfterOpeningDeal());
    }

    private IEnumerator ShowPlayerTurnNoticeAfterOpeningDeal()
    {
        while (IsOpeningDealPending(playerSpawner) ||
               IsOpeningDealPending(opponentSpawner))
        {
            yield return null;
        }

        waitingForOpeningDeal = false;
        if (forceGameOverForTesting)
        {
            OpponentMotherboardHealth = 0;
            UpdateMotherboardHealthUI();
            CheckForGameOver();
            yield break;
        }

        gameUI?.SetCanEndTurn(CanPlayerAct);
        RefreshRerollUI();
        ShowPlayerTurnNotice();
    }

    private static bool IsOpeningDealPending(PlayerCardSpawner spawner)
    {
        return spawner != null && !spawner.IsInitialDealComplete;
    }

    // ======================================================================
    // Card placement
    // ======================================================================

    public bool IsPlayerBattleSlot(Transform slot)
    {
        return IsSlotInRow(slot, playerBattleSlot);
    }

    public bool IsOpponentBattleSlot(Transform slot)
    {
        return IsSlotInRow(slot, opponentBattleSlot);
    }

    private static bool IsSlotInRow(Transform slot, Transform row)
    {
        return slot != null && row != null && slot.parent == row;
    }

    public bool CanStartDrag(DraggableCard card, CardSlot sourceSlot)
    {
        if (!CanPlayerAct || card == null || sourceSlot == null ||
            !sourceSlot.isPlayerSlot)
        {
            return false;
        }

        CardData data = GetCardData(card);

        if (data == null)
            return false;

        // Deployed components may be repositioned or returned to hand without
        // spending another play. The play limit only applies to hand cards.
        if (IsPlayerBattleSlot(sourceSlot.transform))
            return data.cardType == CardType.Component;

        return data.cardType == CardType.Support
            ? HasSupportPlaysLeft
            : HasComponentPlaysLeft;
    }

    public void NotifyPlayerPlayedCard(
        DraggableCard card,
        CardSlot destination,
        Transform sourceSlot = null)
    {
        if (card == null || destination == null)
            return;

        // A drag can also move a component off the board or swap one back
        // into the hand. Refresh both sides before deciding what was played.
        RefreshDeploymentPassives();

        if (!CanPlayerAct)
            return;

        CardData data = GetCardData(card);

        if (data == null)
            return;

        // Moving an existing board component does not count as a new play.
        if (IsPlayerBattleSlot(sourceSlot))
            return;

        if (data.cardType == CardType.Support)
        {
            TryPlaySupportCard(card, destination, data);
            return;
        }

        if (!IsPlayerBattleSlot(destination.transform))
            return;

        if (!HasComponentPlaysLeft)
        {
            Debug.LogWarning(
                "You have used all component plays this turn.");
            return;
        }

        playerComponentPlays++;
    }

    public void ShowCardDetails(
        CardDisplay display,
        bool isOpponentCard = false)
    {
        gameUI?.ShowCardDetails(display, isOpponentCard);
    }

    /// <summary>Consumes a matching hand component to upgrade its deployed copy.</summary>
    public bool TryUpgradeDeployedComponent(
        DraggableCard cardFromHand,
        DraggableCard deployedCard)
    {
        return TryUpgradeComponent(cardFromHand, deployedCard, true);
    }

    /// <summary>Merges matching component cards while both are in the hand.</summary>
    public bool TryUpgradeHandComponent(
        DraggableCard cardFromHand,
        DraggableCard handTarget)
    {
        return TryUpgradeComponent(cardFromHand, handTarget, false);
    }

    private bool TryUpgradeComponent(
        DraggableCard cardFromHand,
        DraggableCard targetCard,
        bool spendsComponentPlay)
    {
        CardDisplay source = GetCardDisplay(cardFromHand);
        CardDisplay target = GetCardDisplay(targetCard);

        if (!CanPlayerAct ||
            (spendsComponentPlay && !HasComponentPlaysLeft) || source == null ||
            target == null || source.Data == null || source.Data != target.Data ||
            source.Data.cardType != CardType.Component)
        {
            return false;
        }

        if (source.StarLevel != target.StarLevel)
        {
            gameUI?.ShowNotice(
                "MERGE CARDS WITH THE SAME STAR LEVEL",
                PlayerSupportColor,
                ShortNoticeDuration);
            return false;
        }

        if (target.StarLevel >= CardDisplay.MaximumStarLevel)
        {
            gameUI?.ShowNotice(
                "THIS COMPONENT IS ALREADY AT MAX STAR LEVEL",
                PlayerSupportColor,
                ShortNoticeDuration);
            return false;
        }

        if (!target.TryUpgradeStarLevel())
            return false;

        if (spendsComponentPlay)
            playerComponentPlays++;

        Destroy(cardFromHand.gameObject);
        RefreshDeploymentPassives();
        string upgradedCardName = string.IsNullOrWhiteSpace(target.Data.cardName)
            ? "COMPONENT"
            : target.Data.cardName.ToUpperInvariant();
        gameUI?.ShowNotice(
            $"{upgradedCardName} REACHED STAR LEVEL {target.StarLevel}",
            new Color(1f, 0.82f, 0.32f),
            ShortNoticeDuration);

        return true;
    }

    // ======================================================================
    // Component deployment passives
    // ======================================================================

    private static List<CardDisplay> GetDeployedDisplays(Transform row)
    {
        List<CardDisplay> displays = new List<CardDisplay>();

        if (row == null)
            return displays;

        for (int i = 0; i < row.childCount; i++)
        {
            DraggableCard card = FindComponentCard(row.GetChild(i));
            CardDisplay display = GetCardDisplay(card);

            if (display != null && display.CurrentHealth > 0)
                displays.Add(display);
        }

        return displays;
    }

    private void RefreshDeploymentPassives()
    {
        List<CardDisplay> playerCards = GetDeployedDisplays(playerBattleSlot);
        List<CardDisplay> opponentCards = GetDeployedDisplays(opponentBattleSlot);
        var desired = new Dictionary<CardDisplay, DeploymentBonuses>();

        foreach (CardDisplay card in playerCards)
            desired[card] = new DeploymentBonuses();
        foreach (CardDisplay card in opponentCards)
            desired[card] = new DeploymentBonuses();

        AddTeamPassiveBonuses(
            playerCards, opponentBattleSlot, desired);
        AddTeamPassiveBonuses(
            opponentCards, playerBattleSlot, desired);

        // Cards that left a slot still remember their previous aura values.
        // Explicitly clear them so swapping or removing a source is reversible.
        var updates = new HashSet<CardDisplay>(cardsWithDeploymentAuras);
        foreach (CardDisplay card in desired.Keys)
            updates.Add(card);

        foreach (CardDisplay card in updates)
        {
            if (card == null)
                continue;

            desired.TryGetValue(card, out DeploymentBonuses bonuses);
            card.SetDeploymentAuraStats(
                bonuses.attack,
                bonuses.defense,
                bonuses.maxHealth,
                bonuses.speed,
                bonuses.pierce,
                bonuses.shield);
        }

        cardsWithDeploymentAuras.Clear();
        foreach (CardDisplay card in desired.Keys)
            cardsWithDeploymentAuras.Add(card);
    }

    private void AddTeamPassiveBonuses(
        List<CardDisplay> team,
        Transform enemyRow,
        Dictionary<CardDisplay, DeploymentBonuses> desired)
    {
        List<CardDisplay> activeSources = GetActivePassiveSources(team);

        foreach (CardDisplay source in activeSources)
        {
            CardData data = source.Data;
            if (data.passiveEffects == null)
                continue;

            foreach (PassiveEffectData effect in data.passiveEffects)
            {
                if (effect == null ||
                    effect.trigger != PassiveTrigger.WhileDeployed ||
                    effect.amount <= 0)
                    continue;

                switch (effect.target)
                {
                    case PassiveTarget.Self:
                        AddPassiveAura(desired, source, effect);
                        break;

                    case PassiveTarget.FriendlyTeam:
                        foreach (CardDisplay ally in team)
                            AddPassiveAura(desired, ally, effect);
                        break;

                    case PassiveTarget.SameLaneOpponent:
                    case PassiveTarget.Opponent:
                        AddSameLanePassiveAura(
                            desired, source, enemyRow, effect);
                        break;

                    case PassiveTarget.LowestHealthFriendly:
                        CardDisplay lowestHealthAlly =
                            FindLowestHealthComponent(team);
                        AddPassiveAura(desired, lowestHealthAlly, effect);
                        break;
                }
            }
        }
    }

    private static List<CardDisplay> GetActivePassiveSources(
        List<CardDisplay> team)
    {
        var activeSources = new List<CardDisplay>();
        var groupCounts = new Dictionary<string, int>();

        foreach (CardDisplay card in team)
        {
            if (card.Data == null || card.Data.passiveEffects == null)
                continue;

            bool hasDeploymentEffect = false;
            foreach (PassiveEffectData effect in card.Data.passiveEffects)
            {
                if (effect != null &&
                    effect.trigger == PassiveTrigger.WhileDeployed &&
                    effect.amount > 0)
                {
                    hasDeploymentEffect = true;
                    break;
                }
            }

            if (!hasDeploymentEffect)
                continue;

            string group = card.Data.passiveStackGroup?.Trim().ToLowerInvariant();
            int limit = card.Data.passiveStackLimit;
            if (string.IsNullOrEmpty(group) || limit <= 0)
            {
                activeSources.Add(card);
                continue;
            }

            groupCounts.TryGetValue(group, out int currentCount);
            if (currentCount >= limit)
                continue;

            groupCounts[group] = currentCount + 1;
            activeSources.Add(card);
        }

        return activeSources;
    }

    private static CardDisplay FindLowestHealthComponent(
        List<CardDisplay> team)
    {
        CardDisplay lowest = null;
        foreach (CardDisplay card in team)
        {
            if (card == null || card.CurrentHealth <= 0)
                continue;

            if (lowest == null || card.CurrentHealth < lowest.CurrentHealth)
                lowest = card;
        }

        return lowest;
    }

    private static void AddPassiveAura(
        Dictionary<CardDisplay, DeploymentBonuses> desired,
        CardDisplay recipient,
        PassiveEffectData effect)
    {
        if (recipient == null || !desired.TryGetValue(recipient, out DeploymentBonuses bonuses))
            return;

        switch (effect.action)
        {
            case PassiveAction.AddAttack:
                bonuses.Add(attack: effect.amount);
                break;
            case PassiveAction.AddDefense:
                bonuses.Add(defense: effect.amount);
                break;
            case PassiveAction.AddMaxHealth:
                bonuses.Add(maxHealth: effect.amount);
                break;
            case PassiveAction.AddSpeed:
                bonuses.Add(speed: effect.amount);
                break;
            case PassiveAction.AddPierce:
                bonuses.Add(pierce: effect.amount);
                break;
            case PassiveAction.AddShield:
                bonuses.Add(shield: effect.amount);
                break;
            case PassiveAction.ReduceShield:
                bonuses.Add(shield: -effect.amount);
                break;
        }

        desired[recipient] = bonuses;
    }

    private void AddSameLanePassiveAura(
        Dictionary<CardDisplay, DeploymentBonuses> desired,
        CardDisplay source,
        Transform enemyRow,
        PassiveEffectData effect)
    {
        if (enemyRow == null)
            return;

        int lane = GetLaneIndex(source);
        if (lane < 0 || lane >= enemyRow.childCount)
            return;

        DraggableCard opposingDraggable =
            FindComponentCard(enemyRow.GetChild(lane));
        CardDisplay opposingCard = GetCardDisplay(opposingDraggable);
        if (opposingCard == null)
            return;

        AddPassiveAura(desired, opposingCard, effect);
    }

    private int GetLaneIndex(CardDisplay display)
    {
        DraggableCard draggable = display.GetComponentInParent<DraggableCard>();
        CardSlot slot = draggable != null
            ? draggable.GetComponentInParent<CardSlot>()
            : null;
        return slot != null ? slot.transform.GetSiblingIndex() : -1;
    }

    // ======================================================================
    // Support cards
    // ======================================================================

    private void TryPlaySupportCard(
        DraggableCard supportCard,
        CardSlot destination,
        CardData supportData)
    {
        bool targetsPlayer =
            IsPlayerBattleSlot(destination.transform);

        bool targetsOpponent =
            IsOpponentBattleSlot(destination.transform);

        bool validTarget =
            supportData.supportEffect == SupportEffect.Stun
                ? targetsOpponent
                : targetsPlayer;

        if (!validTarget)
            return;

        DraggableCard target =
            FindComponentCard(destination.transform, supportCard);

        if (target == null)
        {
            supportCard.transform.SetParent(
                supportCard.parentAfterDrag,
                false);
            return;
        }

        UseSupportCard(supportCard, target, true, targetsPlayer);
    }

    public bool UseSupportCard(
        DraggableCard supportCard,
        DraggableCard targetCard,
        bool playerPlayedCard,
        bool targetIsPlayer)
    {
        if (supportCard == null || targetCard == null)
            return false;

        CardData supportData = GetCardData(supportCard);

        if (supportData == null ||
            supportData.cardType != CardType.Support)
        {
            return false;
        }

        CardDisplay target = GetCardDisplay(targetCard);

        if (target == null || target.Data == null ||
            target.Data.cardType != CardType.Component)
        {
            return false;
        }

        if (playerPlayedCard && !HasSupportPlaysLeft)
            return false;

        if (!IsCardOnExpectedSide(targetCard, targetIsPlayer))
            return false;

        // Healing support cards are wasted on components already at full health.
        if (supportData.supportEffect == SupportEffect.Heal &&
            target.CurrentHealth >= target.CurrentMaxHealth)
        {
            if (playerPlayedCard)
            {
                gameUI?.ShowNotice(
                    "THAT COMPONENT IS ALREADY AT FULL HEALTH",
                    Color.white,
                    ShortNoticeDuration);
            }

            return false;
        }

        target.ApplySupport(
            supportData.supportEffect,
            supportData.supportAmount,
            supportData.cardName);

        if (playerPlayedCard)
            playerSupportPlays++;

        ShowSupportNotice(supportData, target, playerPlayedCard);
        Destroy(supportCard.gameObject);

        return true;
    }

    private bool IsCardOnExpectedSide(
        DraggableCard card,
        bool expectPlayerSide)
    {
        Transform parent = card.transform.parent;

        CardSlot slot = parent != null
            ? parent.GetComponent<CardSlot>()
            : null;

        return slot != null &&
            IsPlayerBattleSlot(slot.transform) == expectPlayerSide;
    }

    private void ShowSupportNotice(
        CardData supportData,
        CardDisplay target,
        bool playerPlayedCard)
    {
        string targetName = target.Data.cardName;

        string effectText = supportData.supportEffect switch
        {
            SupportEffect.Heal =>
                $"repaired {targetName}",

            SupportEffect.AttackBuff =>
                $"boosted {targetName}'s attack",

            SupportEffect.DefenseBuff =>
                $"reinforced {targetName}",

            SupportEffect.HealAndBuff =>
                $"upgraded {targetName}",

            SupportEffect.SpeedBuff =>
                $"boosted {targetName}'s speed",

            SupportEffect.Stun =>
                $"stunned {targetName}",

            SupportEffect.Shield =>
                $"shielded {targetName}",

            _ => $"used {supportData.cardName} on {targetName}"
        };

        string message = effectText.ToUpperInvariant();

        if (!playerPlayedCard)
            message = $"OPPONENT {message}";

        Color color = playerPlayedCard
            ? PlayerSupportColor
            : OpponentColor;

        gameUI?.ShowNotice(message, color, ShortNoticeDuration);
    }

    // ======================================================================
    // Player actions
    // ======================================================================

    public void BeginReroll()
    {
        if (!CanPlayerAct ||
            rerollsRemaining <= 0 ||
            playerSpawner == null)
        {
            return;
        }

        if (playerSpawner.HasEmptyHandSlot())
        {
            if (!playerSpawner.DrawCardIntoEmptyHandSlot())
            {
                gameUI?.ShowNotice(
                    "NO CARD COULD BE DRAWN",
                    Color.white,
                    ShortNoticeDuration);
                return;
            }

            SpendRerollCharge();
            return;
        }

        waitingForRerollSelection = true;
        if (gameUI == null ||
            !gameUI.ShowRerollSelection(playerSpawner.GetHandCardLabels()))
        {
            waitingForRerollSelection = false;
            Debug.LogWarning("Reroll selection popup is not assigned in the scene.");
            return;
        }

        gameUI.SetCanEndTurn(false);
    }

    public void SelectRerollCard(int handSlotIndex)
    {
        if (!waitingForRerollSelection || IsGameOver ||
            !IsPlayerTurn || waitingForOpponent || waitingForOpeningDeal ||
            playerSpawner == null)
        {
            return;
        }

        if (!playerSpawner.RerollHand(handSlotIndex))
            return;

        waitingForRerollSelection = false;
        gameUI?.HideRerollSelection();
        gameUI?.SetCanEndTurn(CanPlayerAct);
        SpendRerollCharge();
    }

    public void CancelRerollSelection()
    {
        if (!waitingForRerollSelection)
            return;

        waitingForRerollSelection = false;
        gameUI?.HideRerollSelection();
        gameUI?.SetCanEndTurn(CanPlayerAct);
        RefreshRerollUI();
    }

    private void SpendRerollCharge()
    {
        rerollsRemaining--;
        RefreshRerollUI();

        gameUI?.ShowNotice(
            $"NEW CARD DRAWN  •  {rerollsRemaining} LEFT",
            RerollColor,
            ShortNoticeDuration);
    }

    public void EndPlayerTurn()
    {
        if (CanPlayerAct)
            StartCoroutine(PlayOpponentTurn());
    }

    // ======================================================================
    // Turn flow
    // ======================================================================

    private IEnumerator PlayOpponentTurn()
    {
        BeginOpponentTurn();

        yield return new WaitForSeconds(turnChangeDelay);

        yield return DrawCards(opponentSpawner);
        yield return LetOpponentPlay();

        RefreshDeploymentPassives();

        yield return ResolveCombatRound();
        UpdateMotherboardHealthUI();
        CheckForGameOver();

        if (IsGameOver)
            yield break;

        yield return DrawCards(playerSpawner);

        BeginPlayerTurn();
    }

    private void BeginPlayerTurn()
    {
        playerComponentPlays = 0;
        playerSupportPlays = 0;
        waitingForOpponent = false;
        IsPlayerTurn = true;

        gameUI?.SetCanEndTurn(true);
        RefreshRerollUI();
        ShowPlayerTurnNotice();
    }

    private void BeginOpponentTurn()
    {
        waitingForOpponent = true;
        IsPlayerTurn = false;

        gameUI?.SetCanEndTurn(false);
        gameUI?.ShowNotice("OPPONENT TURN", OpponentColor);
    }

    private IEnumerator DrawCards(PlayerCardSpawner spawner)
    {
        spawner?.DrawCards(cardsDrawnPerTurn);

        if (cardsDrawnPerTurn > 0)
            yield return new WaitForSeconds(DrawDelay);
    }

    private IEnumerator LetOpponentPlay()
    {
        if (opponentAI == null)
        {
            Debug.LogWarning(
                "BattleTurnManager has no OpponentAI assigned.");

            yield break;
        }

        yield return StartCoroutine(
            opponentAI.PlayTurn(
                componentPlaysPerTurn,
                playerBattleSlot,
                this));
    }

    // ======================================================================
    // Combat
    // ======================================================================

    private IEnumerator ResolveCombatRound()
    {
        if (playerBattleSlot == null || opponentBattleSlot == null)
            yield break;

        int laneCount = Mathf.Min(
            playerBattleSlot.childCount,
            opponentBattleSlot.childCount);

        for (int i = 0; i < laneCount; i++)
        {
            Transform playerLane = playerBattleSlot.GetChild(i);
            Transform opponentLane = opponentBattleSlot.GetChild(i);

            if (animateLaneByLaneCombat)
                yield return ResolveLaneWithAnimation(playerLane, opponentLane);
            else
                ResolveLane(playerLane, opponentLane);

            if (animateLaneByLaneCombat)
            {
                UpdateMotherboardHealthUI();

                if (i < laneCount - 1 && laneTransitionDelay > 0f)
                    yield return new WaitForSeconds(laneTransitionDelay);
            }
        }

        RefreshDeploymentPassives();
        RefreshRerollUI();
    }

    private IEnumerator ResolveLaneWithAnimation(
        Transform playerLane,
        Transform opponentLane)
    {
        DraggableCard playerCard = FindComponentCard(playerLane);
        DraggableCard opponentCard = FindComponentCard(opponentLane);
        CardDisplay player = GetCardDisplay(playerCard);
        CardDisplay opponent = GetCardDisplay(opponentCard);

        if (player != null && opponent != null)
        {
            yield return ResolveComponentFightWithAnimation(player, opponent);
            ApplyDuelResults(playerCard, opponentCard, player, opponent);

            if (player != null)
                player.EndCombatRound();
            if (opponent != null)
                opponent.EndCombatRound();
        }
        else if (player != null)
        {
            bool attacked = !player.IsStunned;
            ResolveUnopposedCard(player, false);
            if (attacked)
                yield return WaitForAttackDisplay();
        }
        else if (opponent != null)
        {
            bool attacked = !opponent.IsStunned;
            ResolveUnopposedCard(opponent, true);
            if (attacked)
                yield return WaitForAttackDisplay();
        }
    }

    private IEnumerator ResolveComponentFightWithAnimation(
        CardDisplay player,
        CardDisplay opponent)
    {
        // Calculate both strikes up front, matching the fast combat rules.
        int playerDamage = CalculateDamage(
            GetCombatAttack(player),
            opponent.GetEffectiveDefenseAgainst(player));
        int opponentDamage = CalculateDamage(
            GetCombatAttack(opponent),
            player.GetEffectiveDefenseAgainst(opponent));
        List<CardDisplay> playerTeam = GetDeployedDisplays(playerBattleSlot);
        List<CardDisplay> opponentTeam = GetDeployedDisplays(opponentBattleSlot);

        if (player.CurrentSpeed == opponent.CurrentSpeed)
        {
            if (CanStrike(player))
            {
                yield return AnimateCardStrike(player, opponent, () =>
                    TryStrike(player, opponent, playerDamage, opponentTeam, playerTeam));
                yield return WaitForAttackDisplay();
            }

            if (CanStrike(opponent))
            {
                yield return AnimateCardStrike(opponent, player, () =>
                    TryStrike(opponent, player, opponentDamage, playerTeam, opponentTeam));
                yield return WaitForAttackDisplay();
            }

            yield break;
        }

        bool playerIsFaster = player.CurrentSpeed > opponent.CurrentSpeed;
        CardDisplay first = playerIsFaster ? player : opponent;
        CardDisplay second = playerIsFaster ? opponent : player;
        int firstDamage = playerIsFaster ? playerDamage : opponentDamage;
        int secondDamage = playerIsFaster ? opponentDamage : playerDamage;
        List<CardDisplay> firstDefenderTeam = playerIsFaster ? opponentTeam : playerTeam;
        List<CardDisplay> secondDefenderTeam = playerIsFaster ? playerTeam : opponentTeam;
        List<CardDisplay> firstAttackerTeam = playerIsFaster ? playerTeam : opponentTeam;
        List<CardDisplay> secondAttackerTeam = playerIsFaster ? opponentTeam : playerTeam;

        bool firstAttacks = CanStrike(first);
        if (firstAttacks)
        {
            yield return AnimateCardStrike(first, second, () =>
                TryStrike(first, second, firstDamage, firstDefenderTeam, firstAttackerTeam));
            yield return WaitForAttackDisplay();
        }

        // A slower component only retaliates if it survives, as before.
        if (second.CurrentHealth > 0)
        {
            bool secondAttacks = CanStrike(second);
            if (secondAttacks)
            {
                yield return AnimateCardStrike(second, first, () =>
                    TryStrike(second, first, secondDamage, secondDefenderTeam, secondAttackerTeam));
                yield return WaitForAttackDisplay();
            }
        }
    }

    private IEnumerator AnimateCardStrike(
        CardDisplay attacker,
        CardDisplay defender,
        System.Action applyStrike)
    {
        Transform attackerRoot = GetCardRoot(attacker);
        Transform defenderRoot = GetCardRoot(defender);

        if (attackerRoot == null || defenderRoot == null)
        {
            applyStrike?.Invoke();
            yield break;
        }

        CardHover[] attackerHover = attackerRoot.GetComponentsInChildren<CardHover>(true);
        CardHover[] defenderHover = defenderRoot.GetComponentsInChildren<CardHover>(true);
        SetHoverEnabled(attackerHover, false);
        SetHoverEnabled(defenderHover, false);

        Vector3 attackerStart = attackerRoot.position;
        Vector3 defenderStart = defenderRoot.position;
        Vector3 attackerScale = attackerRoot.localScale;
        Quaternion attackerRotation = attackerRoot.localRotation;
        Vector3 defenderScale = defenderRoot.localScale;
        Vector3 direction = (defenderStart - attackerStart).normalized;
        float cardWidth = attackerRoot is RectTransform attackerRect
            ? attackerRect.rect.width * attackerRoot.lossyScale.x
            : 1f;
        Vector3 lungePosition = attackerStart + direction * cardWidth * 0.28f;
        float turnDirection = direction.x >= 0f ? 1f : -1f;

        yield return AnimateTransform(
            attackerRoot,
            attackerStart,
            lungePosition,
            attackerScale,
            attackerScale * 1.08f,
            attackerRotation,
            attackerRotation * Quaternion.Euler(0f, 0f, -8f * turnDirection),
            attackLungeDuration);

        // Apply combat exactly when the moving card reaches its target.
        applyStrike?.Invoke();

        float reactionTime = Mathf.Max(0.01f, hitReactionDuration);
        float elapsed = 0f;
        float hitWidth = defenderRoot is RectTransform defenderRect
            ? defenderRect.rect.width * defenderRoot.lossyScale.x
            : cardWidth;

        while (elapsed < reactionTime && defenderRoot != null)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / reactionTime);
            float shake = Mathf.Sin(progress * Mathf.PI * 6f) * (1f - progress);
            defenderRoot.position = defenderStart +
                Vector3.right * shake * hitWidth * 0.035f;
            defenderRoot.localScale = Vector3.Lerp(
                defenderScale,
                defenderScale * 1.07f,
                Mathf.Sin(progress * Mathf.PI));
            yield return null;
        }

        if (defenderRoot != null)
        {
            defenderRoot.position = defenderStart;
            defenderRoot.localScale = defenderScale;
        }

        if (attackerRoot != null)
        {
            yield return AnimateTransform(
                attackerRoot,
                attackerRoot.position,
                attackerStart,
                attackerScale,
                attackerScale,
                attackerRotation,
                attackerRotation,
                attackLungeDuration * 0.75f);
        }

        SetHoverEnabled(attackerHover, true);
        SetHoverEnabled(defenderHover, true);
        attackerRoot.GetComponentInChildren<CardHover>(true)?.RefreshRestPosition();
        defenderRoot.GetComponentInChildren<CardHover>(true)?.RefreshRestPosition();
    }

    private static Transform GetCardRoot(CardDisplay display)
    {
        if (display == null)
            return null;

        DraggableCard card = display.GetComponentInParent<DraggableCard>();
        if (card == null)
            card = display.GetComponentInChildren<DraggableCard>(true);

        return card != null ? card.transform : display.transform;
    }

    private static void SetHoverEnabled(CardHover[] hoverComponents, bool enabled)
    {
        foreach (CardHover hover in hoverComponents)
        {
            if (hover != null)
                hover.enabled = enabled;
        }
    }

    private static IEnumerator AnimateTransform(
        Transform target,
        Vector3 fromPosition,
        Vector3 toPosition,
        Vector3 fromScale,
        Vector3 toScale,
        Quaternion fromRotation,
        Quaternion toRotation,
        float duration)
    {
        if (target == null)
            yield break;

        if (duration <= 0f)
        {
            target.position = toPosition;
            target.localScale = toScale;
            target.localRotation = toRotation;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            target.position = Vector3.LerpUnclamped(fromPosition, toPosition, eased);
            target.localScale = Vector3.LerpUnclamped(fromScale, toScale, eased);
            target.localRotation = Quaternion.SlerpUnclamped(
                fromRotation, toRotation, eased);
            yield return null;
        }

        if (target != null)
        {
            target.position = toPosition;
            target.localScale = toScale;
            target.localRotation = toRotation;
        }
    }

    private static bool CanStrike(CardDisplay card)
    {
        return card != null && !card.IsStunned && card.CurrentHealth > 0;
    }

    private IEnumerator WaitForAttackDisplay()
    {
        if (attackDisplayDelay > 0f)
            yield return new WaitForSeconds(attackDisplayDelay);
    }

    private void ResolveLane(
        Transform playerLane,
        Transform opponentLane)
    {
        DraggableCard playerCard = FindComponentCard(playerLane);
        DraggableCard opponentCard = FindComponentCard(opponentLane);

        CardDisplay player = GetCardDisplay(playerCard);
        CardDisplay opponent = GetCardDisplay(opponentCard);

        if (player != null && opponent != null)
        {
            ResolveComponentFight(player, opponent);
            ApplyDuelResults(
                playerCard,
                opponentCard,
                player,
                opponent);

            if (player != null)
                player.EndCombatRound();

            if (opponent != null)
                opponent.EndCombatRound();
        }
        else if (player != null)
        {
            ResolveUnopposedCard(player, false);
        }
        else if (opponent != null)
        {
            ResolveUnopposedCard(opponent, true);
        }
    }

    private void ResolveUnopposedCard(
        CardDisplay card,
        bool damagePlayer)
    {
        if (!card.IsStunned)
            AttackMotherboard(card, damagePlayer);

        card.EndCombatRound();
    }

    private void ResolveComponentFight(
        CardDisplay player,
        CardDisplay opponent)
    {
        // Lock damage values before either component attacks.
        int playerDamage = CalculateDamage(
            GetCombatAttack(player),
            opponent.GetEffectiveDefenseAgainst(player));

        int opponentDamage = CalculateDamage(
            GetCombatAttack(opponent),
            player.GetEffectiveDefenseAgainst(opponent));

        List<CardDisplay> playerTeam =
            GetDeployedDisplays(playerBattleSlot);

        List<CardDisplay> opponentTeam =
            GetDeployedDisplays(opponentBattleSlot);

        if (player.CurrentSpeed == opponent.CurrentSpeed)
        {
            TryStrike(player, opponent, playerDamage, opponentTeam, playerTeam);
            TryStrike(opponent, player, opponentDamage, playerTeam, opponentTeam);
            return;
        }

        bool playerIsFaster =
            player.CurrentSpeed > opponent.CurrentSpeed;

        CardDisplay first = playerIsFaster ? player : opponent;
        CardDisplay second = playerIsFaster ? opponent : player;

        int firstDamage =
            playerIsFaster ? playerDamage : opponentDamage;

        int secondDamage =
            playerIsFaster ? opponentDamage : playerDamage;

        List<CardDisplay> firstDefenderTeam =
            playerIsFaster ? opponentTeam : playerTeam;

        List<CardDisplay> secondDefenderTeam =
            playerIsFaster ? playerTeam : opponentTeam;
        List<CardDisplay> firstAttackerTeam =
            playerIsFaster ? playerTeam : opponentTeam;
        List<CardDisplay> secondAttackerTeam =
            playerIsFaster ? opponentTeam : playerTeam;

        TryStrike(
            first,
            second,
            firstDamage,
            firstDefenderTeam,
            firstAttackerTeam);

        // The slower component retaliates only if it survives.
        if (second.CurrentHealth > 0)
        {
            TryStrike(
                second,
                first,
                secondDamage,
                secondDefenderTeam,
                secondAttackerTeam);
        }
    }

    private static void TryStrike(
        CardDisplay attacker,
        CardDisplay defender,
        int damage,
        List<CardDisplay> defenderTeam,
        List<CardDisplay> attackerTeam)
    {
        if (attacker == null ||
            defender == null ||
            attacker.IsStunned ||
            attacker.CurrentHealth <= 0)
        {
            return;
        }

        attacker.PlayAttackEffect();

        defender.TakeDamage(damage, attacker, defenderTeam);

        attacker.RegisterResolvedAttack(attackerTeam, defender);
    }

    private void ApplyDuelResults(
        DraggableCard playerCard,
        DraggableCard opponentCard,
        CardDisplay player,
        CardDisplay opponent)
    {
        bool playerDestroyed = player.CurrentHealth <= 0;
        bool opponentDestroyed = opponent.CurrentHealth <= 0;

        if (playerDestroyed)
        {
            DamageMotherboard(
                true,
                motherboardPenaltyForLostComponent);

            Destroy(playerCard.gameObject);
        }

        if (opponentDestroyed)
        {
            DamageMotherboard(
                false,
                motherboardPenaltyForLostComponent);

            RewardRerollForDestroyedOpponentComponent();

            Destroy(opponentCard.gameObject);
        }

        if (playerDestroyed || opponentDestroyed)
            RefreshDeploymentPassives();

        // Winning a duel does not cause a direct motherboard attack.
    }

    private void RewardRerollForDestroyedOpponentComponent()
    {
        if (rerollsRemaining >= MaximumRerolls)
            return;

        rerollsRemaining++;

        gameUI?.ShowNotice(
            "OPPONENT COMPONENT DESTROYED: +1 REROLL",
            RewardColor,
            RewardNoticeDuration);

        RefreshRerollUI();
    }

    // ======================================================================
    // Damage calculations
    // ======================================================================

    private static int GetCombatAttack(CardDisplay card)
    {
        return card != null ? card.CurrentAttack : 0;
    }

    private static int GetDirectDamage(CardDisplay card)
    {
        return GetCombatAttack(card);
    }

    private static int CalculateDamage(int attack, int defense)
    {
        return Mathf.Max(0, attack - defense);
    }

    // ======================================================================
    // Motherboard health and game over
    // ======================================================================

    private void AttackMotherboard(
        CardDisplay attacker,
        bool damagePlayer)
    {
        if (attacker == null || attacker.IsStunned)
            return;

        attacker.PlayAttackEffect();

        DamageMotherboard(
            damagePlayer,
            GetDirectDamage(attacker));
        List<CardDisplay> attackerTeam = damagePlayer
            ? GetDeployedDisplays(opponentBattleSlot)
            : GetDeployedDisplays(playerBattleSlot);
        attacker.RegisterResolvedAttack(attackerTeam, null);
    }

    private void DamageMotherboard(bool damagePlayer, int damage)
    {
        if (damagePlayer)
        {
            PlayerMotherboardHealth = Mathf.Max(
                0,
                PlayerMotherboardHealth - damage);
        }
        else
        {
            OpponentMotherboardHealth = Mathf.Max(
                0,
                OpponentMotherboardHealth - damage);
        }
    }

    private void CheckForGameOver()
    {
        bool playerDefeated = PlayerMotherboardHealth <= 0;
        bool opponentDefeated = OpponentMotherboardHealth <= 0;

        if (!playerDefeated && !opponentDefeated)
            return;

        IsGameOver = true;
        IsPlayerTurn = false;
        waitingForOpponent = false;

        gameUI?.SetCanEndTurn(false);
        RefreshRerollUI();
        gameUI?.HideCardDetails();

        if (playerDefeated && opponentDefeated)
        {
            ShowGameOverNotice(
                "Draw",
                Color.white);
        }
        else if (opponentDefeated)
        {
            ShowGameOverNotice(
                "Victory",
                PlayerTurnColor);
        }
        else
        {
            ShowGameOverNotice(
                "Defeat",
                DefeatColor);
        }
    }

    // ======================================================================
    // UI helpers
    // ======================================================================

    private void UpdateMotherboardHealthUI()
    {
        gameUI?.SetMotherboardHealth(
            PlayerMotherboardHealth,
            PlayerMotherboardMaxHealth,
            OpponentMotherboardHealth,
            OpponentMotherboardMaxHealth);
    }

    private void RefreshRerollUI()
    {
        gameUI?.SetRerolls(rerollsRemaining, CanPlayerAct);
    }

    private void ShowPlayerTurnNotice()
    {
        gameUI?.ShowNotice("YOUR TURN", PlayerTurnColor);
    }

    private void ShowGameOverNotice(string message, Color color)
    {
        gameUI?.ShowGameOver(message, color);
    }

    // ======================================================================
    // Card lookup helpers
    // ======================================================================

    private static DraggableCard FindComponentCard(
        Transform lane,
        DraggableCard excluded = null)
    {
        if (lane == null)
            return null;

        foreach (DraggableCard card in
            lane.GetComponentsInChildren<DraggableCard>(true))
        {
            if (card == excluded)
                continue;

            CardData data = GetCardData(card);

            if (data != null && data.cardType == CardType.Component)
                return card;
        }

        return null;
    }

    private static CardDisplay GetCardDisplay(DraggableCard card)
    {
        return card != null
            ? card.GetComponentInChildren<CardDisplay>(true)
            : null;
    }

    private static CardData GetCardData(DraggableCard card)
    {
        CardDisplay display = GetCardDisplay(card);
        return display != null ? display.Data : null;
    }
}
