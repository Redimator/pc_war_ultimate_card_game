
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

    public static BattleTurnManager Instance { get; private set; }

    public bool IsPlayerTurn { get; private set; } = true;
    public bool IsGameOver { get; private set; }

    public bool CanPlayerAct =>
        IsPlayerTurn && !waitingForOpponent && !IsGameOver;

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
        rerollsRemaining = MaximumRerolls;
        PlayerMotherboardHealth = startingMotherboardHealth;
        OpponentMotherboardHealth = startingMotherboardHealth;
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
        gameUI.SetCanEndTurn(true);
        RefreshRerollUI();
        ShowPlayerTurnNotice();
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
        CardDisplay activeGpu = null;
        CardDisplay activePsu = null;
        bool hasRam = false;

        foreach (CardDisplay card in team)
        {
            if (card.Data == null)
                continue;

            switch (card.Data.componentPassive)
            {
                case ComponentPassive.GpuTeamBoost:
                    if (activeGpu == null)
                        activeGpu = card;
                    break;
                case ComponentPassive.PsuPower:
                    if (activePsu == null)
                        activePsu = card;
                    break;
                case ComponentPassive.RamSpeed:
                    hasRam = true;
                    break;
            }
        }

        foreach (CardDisplay card in team)
        {
            DeploymentBonuses bonuses = desired[card];

            if (activeGpu != null)
            {
                bonuses.Add(attack: 6);
                if (card == activeGpu)
                    bonuses.Add(speed: 2, pierce: 3);
            }

            if (activePsu != null)
                bonuses.Add(maxHealth: 6, shield: 5);

            if (hasRam)
                bonuses.Add(speed: 4);

            switch (card.Data.componentPassive)
            {
                case ComponentPassive.Hdd:
                    bonuses.Add(maxHealth: 5, shield: 12);
                    int lane = GetLaneIndex(card);
                    if (enemyRow != null && lane >= 0 && lane < enemyRow.childCount)
                    {
                        DraggableCard opposingDraggable =
                            FindComponentCard(enemyRow.GetChild(lane));
                        CardDisplay opposingCard =
                            GetCardDisplay(opposingDraggable);
                        if (opposingCard != null)
                        {
                            DeploymentBonuses enemyBonuses = desired[opposingCard];
                            enemyBonuses.Add(shield: -5);
                            desired[opposingCard] = enemyBonuses;
                        }
                    }
                    break;

                case ComponentPassive.Ssd:
                    bonuses.Add(attack: 5, speed: 10);
                    break;
            }

            desired[card] = bonuses;
        }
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

    public void RerollHand()
    {
        if (!CanPlayerAct ||
            rerollsRemaining <= 0 ||
            playerSpawner == null)
        {
            return;
        }

        if (!playerSpawner.RerollHand())
        {
            gameUI?.ShowNotice(
                "NO CARDS TO REROLL",
                Color.white,
                ShortNoticeDuration);

            return;
        }

        rerollsRemaining--;
        RefreshRerollUI();

        gameUI?.ShowNotice(
            $"HAND REROLLED  •  {rerollsRemaining} LEFT",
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

        ResolveCombatRound();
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

    private void ResolveCombatRound()
    {
        if (playerBattleSlot == null || opponentBattleSlot == null)
            return;

        int laneCount = Mathf.Min(
            playerBattleSlot.childCount,
            opponentBattleSlot.childCount);

        for (int i = 0; i < laneCount; i++)
        {
            ResolveLane(
                playerBattleSlot.GetChild(i),
                opponentBattleSlot.GetChild(i));
        }

        RefreshDeploymentPassives();
        RefreshRerollUI();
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
            TryStrike(player, opponent, playerDamage, opponentTeam);
            TryStrike(opponent, player, opponentDamage, playerTeam);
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

        TryStrike(
            first,
            second,
            firstDamage,
            firstDefenderTeam);

        // The slower component retaliates only if it survives.
        if (second.CurrentHealth > 0)
        {
            TryStrike(
                second,
                first,
                secondDamage,
                secondDefenderTeam);
        }
    }

    private static void TryStrike(
        CardDisplay attacker,
        CardDisplay defender,
        int damage,
        List<CardDisplay> defenderTeam)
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

        // Preserve the Network Card stun through the end-of-round update.
        if (damage > 0 &&
            defender.Data != null &&
            defender.Data.componentPassive ==
                ComponentPassive.NetworkCard)
        {
            attacker.StunForRounds(2);
        }

        attacker.RegisterResolvedAttack();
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
        attacker.RegisterResolvedAttack();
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
                "DRAW — BOTH MOTHERBOARDS DESTROYED",
                Color.white);
        }
        else if (opponentDefeated)
        {
            ShowGameOverNotice(
                "VICTORY — OPPONENT MOTHERBOARD DESTROYED",
                PlayerTurnColor);
        }
        else
        {
            ShowGameOverNotice(
                "DEFEAT — YOUR MOTHERBOARD WAS DESTROYED",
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
        gameUI?.ShowPersistentNotice(message, color);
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
