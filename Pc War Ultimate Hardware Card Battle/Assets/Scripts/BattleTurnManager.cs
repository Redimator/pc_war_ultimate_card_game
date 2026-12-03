using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Owns turn flow, card effects, combat, and motherboard health.</summary>
public class BattleTurnManager : MonoBehaviour
{
    public static BattleTurnManager Instance { get; private set; }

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
    [SerializeField, Min(0)] private int cardsDrawnPerTurn = 2;
    [SerializeField, Min(0)] private int maximumRerolls = 2;
    [FormerlySerializedAs("corePenaltyForLostComponent")]
    [SerializeField, Min(0)] private int motherboardPenaltyForLostComponent = 2;
    [SerializeField, Min(0f)] private float turnChangeDelay = 0.55f;

    public bool IsPlayerTurn { get; private set; } = true;
    public bool IsGameOver { get; private set; }
    public bool CanPlayerAct => IsPlayerTurn && !waitingForOpponent && !IsGameOver;
    public int PlayerMotherboardHealth { get; private set; }
    public int OpponentMotherboardHealth { get; private set; }
    public int PlayerMotherboardMaxHealth => startingMotherboardHealth;
    public int OpponentMotherboardMaxHealth => startingMotherboardHealth;
    public int ComponentPlaysPerTurn => componentPlaysPerTurn;

    private int playerComponentPlays;
    private bool waitingForOpponent;
    private PlayerCardSpawner playerSpawner;
    private PlayerCardSpawner opponentSpawner;
    private int rerollsRemaining;

    // ----------------------------------------------------------------------
    // Unity lifecycle and setup
    // ----------------------------------------------------------------------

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

    private void InitializeBattleState()
    {
        rerollsRemaining = maximumRerolls;
        PlayerMotherboardHealth = startingMotherboardHealth;
        OpponentMotherboardHealth = startingMotherboardHealth;
    }

    private void InitializeSceneUI()
    {
        if (gameUI == null)
            gameUI = FindAnyObjectByType<CardGameUI>();

        if (gameUI == null)
        {
            Debug.LogError("BattleTurnManager needs a CardGameUI in the scene.");
            return;
        }

        gameUI.Initialize(this);
        UpdateMotherboardHealthUI();
        gameUI.SetCanEndTurn(true);
        gameUI.SetRerolls(rerollsRemaining, CanPlayerAct);
        gameUI.ShowNotice("YOUR TURN", new Color(0.45f, 0.9f, 0.65f));
    }

    // ----------------------------------------------------------------------
    // Card placement and support cards
    // ----------------------------------------------------------------------

    public bool IsPlayerBattleSlot(Transform slot)
    {
        return slot != null && playerBattleSlot != null && slot.parent == playerBattleSlot;
    }

    public bool IsOpponentBattleSlot(Transform slot)
    {
        return slot != null && opponentBattleSlot != null && slot.parent == opponentBattleSlot;
    }

    public bool CanStartDrag(DraggableCard card, CardSlot sourceSlot)
    {
        if (!CanPlayerAct || card == null || sourceSlot == null || !sourceSlot.isPlayerSlot)
            return false;

        // Deployed components stay in their lane. Supports can still be dragged to targets.
        if (IsPlayerBattleSlot(sourceSlot.transform))
            return false;

        CardData data = GetCardData(card);
        if (data == null)
            return false;

        return data.cardType == CardType.Support || playerComponentPlays < componentPlaysPerTurn;
    }

    public void NotifyPlayerPlayedCard(DraggableCard card, CardSlot destination)
    {
        if (!CanPlayerAct || card == null || destination == null)
            return;

        CardData data = GetCardData(card);
        if (data == null)
            return;

        if (data.cardType == CardType.Support)
        {
            TryPlaySupportCard(card, destination, data);
            return;
        }

        if (!IsPlayerBattleSlot(destination.transform))
            return;

        if (playerComponentPlays >= componentPlaysPerTurn)
        {
            Debug.LogWarning("You have used all component plays this turn.");
            return;
        }

        playerComponentPlays++;
    }

    private void TryPlaySupportCard(DraggableCard supportCard, CardSlot destination, CardData supportData)
    {
        bool targetsPlayer = IsPlayerBattleSlot(destination.transform);
        bool targetsOpponent = IsOpponentBattleSlot(destination.transform);
        bool isStun = supportData.supportEffect == SupportEffect.Stun;

        // Stun is used on an enemy. Other support effects are used on friendly components.
        bool invalidTarget = (!targetsPlayer && !targetsOpponent) ||
                             (isStun && !targetsOpponent) ||
                             (!isStun && !targetsPlayer);
        if (invalidTarget)
            return;

        DraggableCard target = FindComponentCard(destination.transform, supportCard);
        if (target == null)
        {
            supportCard.transform.SetParent(supportCard.parentAfterDrag, false);
            return;
        }

        UseSupportCard(supportCard, target, true, targetsPlayer);
    }

    public bool UseSupportCard(DraggableCard supportCard, DraggableCard targetCard, bool playerPlayedCard, bool targetIsPlayer)
    {
        if (supportCard == null || targetCard == null)
            return false;

        CardData supportData = GetCardData(supportCard);
        CardDisplay targetDisplay = GetCardDisplay(targetCard);
        if (supportData == null || supportData.cardType != CardType.Support ||
            targetDisplay == null || targetDisplay.Data == null ||
            targetDisplay.Data.cardType != CardType.Component)
            return false;

        CardSlot targetSlot = targetCard.transform.parent != null
            ? targetCard.transform.parent.GetComponent<CardSlot>()
            : null;
        bool targetIsOnPlayerSide = targetSlot != null && IsPlayerBattleSlot(targetSlot.transform);
        if (targetSlot == null || targetIsOnPlayerSide != targetIsPlayer)
            return false;

        targetDisplay.ApplySupport(supportData.supportEffect, supportData.supportAmount);
        ShowSupportNotice(supportData, targetDisplay, playerPlayedCard);
        Destroy(supportCard.gameObject);
        return true;
    }

    private void ShowSupportNotice(CardData supportData, CardDisplay target, bool playerPlayedCard)
    {
        string effectName = supportData.supportEffect switch
        {
            SupportEffect.Heal => $"repaired {target.Data.cardName}",
            SupportEffect.AttackBuff => $"boosted {target.Data.cardName}'s attack",
            SupportEffect.DefenseBuff => $"reinforced {target.Data.cardName}",
            SupportEffect.HealAndBuff => $"upgraded {target.Data.cardName}",
            SupportEffect.SpeedBuff => $"boosted {target.Data.cardName}'s speed",
            SupportEffect.Stun => $"stunned {target.Data.cardName}",
            SupportEffect.Shield => $"shielded {target.Data.cardName}",
            _ => $"used {supportData.cardName} on {target.Data.cardName}"
        };

        Color noticeColor = playerPlayedCard
            ? new Color(0.55f, 0.9f, 1f)
            : new Color(1f, 0.68f, 0.42f);
        string message = playerPlayedCard
            ? effectName.ToUpperInvariant()
            : $"OPPONENT {effectName.ToUpperInvariant()}";

        gameUI?.ShowNotice(message, noticeColor, 1.5f);
    }

    public void ShowCardDetails(CardDisplay display, bool isOpponentCard = false)
    {
        gameUI?.ShowCardDetails(display, isOpponentCard);
    }

    // ----------------------------------------------------------------------
    // Player actions and turn changes
    // ----------------------------------------------------------------------

    public void RerollHand()
    {
        if (!CanPlayerAct || rerollsRemaining <= 0 || playerSpawner == null)
            return;

        if (!playerSpawner.RerollHand())
        {
            gameUI?.ShowNotice("NO CARDS TO REROLL", Color.white, 1.5f);
            return;
        }

        rerollsRemaining--;
        gameUI?.SetRerolls(rerollsRemaining, CanPlayerAct);
        gameUI?.ShowNotice($"HAND REROLLED  •  {rerollsRemaining} LEFT", new Color(0.75f, 0.9f, 1f), 1.5f);
    }

    public void EndPlayerTurn()
    {
        if (CanPlayerAct)
            StartCoroutine(PlayOpponentTurn());
    }

    private IEnumerator PlayOpponentTurn()
    {
        BeginOpponentTurn();
        yield return new WaitForSeconds(turnChangeDelay);

        yield return DrawCards(opponentSpawner);
        yield return LetOpponentPlay();

        ResolveCombatRound();
        UpdateMotherboardHealthUI();
        CheckForGameOver();
        if (IsGameOver)
            yield break;

        playerComponentPlays = 0;
        yield return DrawCards(playerSpawner);
        BeginPlayerTurn();
    }

    private void BeginOpponentTurn()
    {
        waitingForOpponent = true;
        IsPlayerTurn = false;
        gameUI?.SetCanEndTurn(false);
        gameUI?.ShowNotice("OPPONENT TURN", new Color(1f, 0.68f, 0.42f));
    }

    private IEnumerator DrawCards(PlayerCardSpawner spawner)
    {
        spawner?.DrawCards(cardsDrawnPerTurn);
        if (cardsDrawnPerTurn > 0)
            yield return new WaitForSeconds(0.45f);
    }

    private IEnumerator LetOpponentPlay()
    {
        if (opponentAI != null)
        {
            yield return StartCoroutine(opponentAI.PlayTurn(componentPlaysPerTurn, playerBattleSlot, this));
        }
        else
        {
            Debug.LogWarning("BattleTurnManager has no OpponentAI assigned.");
        }
    }

    private void BeginPlayerTurn()
    {
        waitingForOpponent = false;
        IsPlayerTurn = true;
        gameUI?.SetCanEndTurn(true);
        gameUI?.SetRerolls(rerollsRemaining, CanPlayerAct);
        gameUI?.ShowNotice("YOUR TURN", new Color(0.45f, 0.9f, 0.65f));
    }

    // ----------------------------------------------------------------------
    // Combat and motherboard health
    // ----------------------------------------------------------------------

    private void ResolveCombatRound()
    {
        if (playerBattleSlot == null || opponentBattleSlot == null)
            return;

        int laneCount = Mathf.Min(playerBattleSlot.childCount, opponentBattleSlot.childCount);
        for (int laneIndex = 0; laneIndex < laneCount; laneIndex++)
            ResolveLane(playerBattleSlot.GetChild(laneIndex), opponentBattleSlot.GetChild(laneIndex));

        gameUI?.SetRerolls(rerollsRemaining, CanPlayerAct);
    }

    private void ResolveLane(Transform playerLane, Transform opponentLane)
    {
        DraggableCard playerCard = FindComponentCard(playerLane);
        DraggableCard opponentCard = FindComponentCard(opponentLane);
        CardDisplay player = GetCardDisplay(playerCard);
        CardDisplay opponent = GetCardDisplay(opponentCard);

        if (player != null && opponent != null)
        {
            ResolveComponentFight(player, opponent);
            ApplyDuelResults(playerCard, opponentCard, player, opponent);
            player.EndCombatRound();
            opponent.EndCombatRound();
            return;
        }

        if (player != null)
        {
            if (!player.IsStunned)
                DamageMotherboard(false, GetDirectDamage(player));
            player.EndCombatRound();
        }
        else if (opponent != null)
        {
            if (!opponent.IsStunned)
                DamageMotherboard(true, GetDirectDamage(opponent));
            opponent.EndCombatRound();
        }
    }

    private void ApplyDuelResults(DraggableCard playerCard, DraggableCard opponentCard, CardDisplay player, CardDisplay opponent)
    {
        bool playerDestroyed = player.CurrentHealth <= 0;
        bool opponentDestroyed = opponent.CurrentHealth <= 0;

        if (playerDestroyed)
        {
            PlayerMotherboardHealth = Mathf.Max(0, PlayerMotherboardHealth - motherboardPenaltyForLostComponent);
            Destroy(playerCard.gameObject);
        }

        if (opponentDestroyed)
        {
            OpponentMotherboardHealth = Mathf.Max(0, OpponentMotherboardHealth - motherboardPenaltyForLostComponent);
            RewardRerollForDestroyedOpponentComponent();
            Destroy(opponentCard.gameObject);
        }

        // A survivor attacks the opposing motherboard when its lane is cleared.
        if (playerDestroyed && !opponentDestroyed)
            DamageMotherboard(true, GetDirectDamage(opponent));
        else if (opponentDestroyed && !playerDestroyed)
            DamageMotherboard(false, GetDirectDamage(player));
    }

    private static void ResolveComponentFight(CardDisplay player, CardDisplay opponent)
    {
        int playerAttack = GetCombatAttack(player);
        int opponentAttack = GetCombatAttack(opponent);
        int playerDefense = GetCombatDefense(player);
        int opponentDefense = GetCombatDefense(opponent);

        if (player.CurrentSpeed == opponent.CurrentSpeed)
        {
            if (!player.IsStunned)
                opponent.TakeDamage(CalculateDamage(playerAttack, opponentDefense));
            if (!opponent.IsStunned)
                player.TakeDamage(CalculateDamage(opponentAttack, playerDefense));
            return;
        }

        CardDisplay firstAttacker = player.CurrentSpeed > opponent.CurrentSpeed ? player : opponent;
        CardDisplay secondAttacker = firstAttacker == player ? opponent : player;
        int firstAttack = firstAttacker == player ? playerAttack : opponentAttack;
        int secondAttack = secondAttacker == player ? playerAttack : opponentAttack;
        int firstTargetDefense = firstAttacker == player ? opponentDefense : playerDefense;
        int secondTargetDefense = secondAttacker == player ? opponentDefense : playerDefense;

        if (!firstAttacker.IsStunned)
            secondAttacker.TakeDamage(CalculateDamage(firstAttack, firstTargetDefense));

        // The slower component only retaliates if it survived the first attack.
        if (secondAttacker.CurrentHealth > 0 && !secondAttacker.IsStunned)
            firstAttacker.TakeDamage(CalculateDamage(secondAttack, secondTargetDefense));
    }

    private static int GetCombatAttack(CardDisplay card)
    {
        int passiveBonus = card.Data.componentPassive == ComponentPassive.CpuTurbo ? 2 : 0;
        return card.CurrentAttack + passiveBonus;
    }

    private static int GetCombatDefense(CardDisplay card)
    {
        int passiveBonus = card.Data.componentPassive == ComponentPassive.RamFirewall ? 2 : 0;
        return card.CurrentDefense + passiveBonus;
    }

    private static int GetDirectDamage(CardDisplay card)
    {
        int passiveBonus = card.Data.componentPassive == ComponentPassive.GpuOverdrive ? 2 : 0;
        return GetCombatAttack(card) + passiveBonus;
    }

    private void DamageMotherboard(bool damagePlayer, int damage)
    {
        if (damagePlayer)
            PlayerMotherboardHealth = Mathf.Max(0, PlayerMotherboardHealth - damage);
        else
            OpponentMotherboardHealth = Mathf.Max(0, OpponentMotherboardHealth - damage);
    }

    private void RewardRerollForDestroyedOpponentComponent()
    {
        if (rerollsRemaining >= maximumRerolls)
            return;

        rerollsRemaining++;
        gameUI?.ShowNotice("OPPONENT COMPONENT DESTROYED: +1 REROLL", new Color(0.7f, 1f, 0.75f), 1.6f);
        gameUI?.SetRerolls(rerollsRemaining, CanPlayerAct);
    }

    private static int CalculateDamage(int attack, int defense)
    {
        return Mathf.Max(1, attack - defense);
    }

    private void CheckForGameOver()
    {
        if (PlayerMotherboardHealth > 0 && OpponentMotherboardHealth > 0)
            return;

        IsGameOver = true;
        waitingForOpponent = false;
        IsPlayerTurn = false;
        gameUI?.SetCanEndTurn(false);
        gameUI?.SetRerolls(rerollsRemaining, false);

        if (PlayerMotherboardHealth <= 0 && OpponentMotherboardHealth <= 0)
            gameUI?.ShowNotice("DRAW — BOTH MOTHERBOARDS DESTROYED", Color.white, 30f);
        else if (OpponentMotherboardHealth <= 0)
            gameUI?.ShowNotice("VICTORY — OPPONENT MOTHERBOARD DESTROYED", new Color(0.45f, 0.9f, 0.65f), 30f);
        else
            gameUI?.ShowNotice("DEFEAT — YOUR MOTHERBOARD WAS DESTROYED", new Color(1f, 0.5f, 0.45f), 30f);
    }

    private void UpdateMotherboardHealthUI()
    {
        gameUI?.SetMotherboardHealth(
            PlayerMotherboardHealth,
            startingMotherboardHealth,
            OpponentMotherboardHealth,
            startingMotherboardHealth);
    }

    // ----------------------------------------------------------------------
    // Card lookup helpers
    // ----------------------------------------------------------------------

    private void FindCardSpawners()
    {
        PlayerCardSpawner[] spawners = FindObjectsByType<PlayerCardSpawner>(FindObjectsSortMode.None);
        foreach (PlayerCardSpawner spawner in spawners)
        {
            if (spawner.IsOpponentSpawner)
                opponentSpawner = spawner;
            else
                playerSpawner = spawner;
        }

        if (playerSpawner == null || opponentSpawner == null)
            Debug.LogWarning("Could not find both player and opponent card spawners.");
    }

    private static DraggableCard FindComponentCard(Transform lane, DraggableCard excluded = null)
    {
        if (lane == null)
            return null;

        DraggableCard[] cards = lane.GetComponentsInChildren<DraggableCard>(true);
        foreach (DraggableCard card in cards)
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
        return card != null ? card.GetComponentInChildren<CardDisplay>(true) : null;
    }

    private static CardData GetCardData(DraggableCard card)
    {
        CardDisplay display = GetCardDisplay(card);
        return display != null ? display.Data : null;
    }
}
