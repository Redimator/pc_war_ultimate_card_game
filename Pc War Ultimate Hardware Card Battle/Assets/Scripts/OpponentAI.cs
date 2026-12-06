using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AIDifficulty
{
    Easy,
    Normal,
    Hard,
    Insane
}

/// <summary>Chooses component lanes and support targets for the opponent.</summary>
public class OpponentAI : MonoBehaviour
{
    // ======================================================================
    // Inspector settings
    // ======================================================================

    [Header("Difficulty")]
    [SerializeField] private AIDifficulty difficulty = AIDifficulty.Normal;

    [Header("Opponent Hand")]
    [SerializeField] private Transform opponentHand;

    [Header("Battle Slots")]
    [SerializeField] private Transform[] opponentSlots;

    [Header("Decision Timing")]
    [SerializeField, Min(0f)] private float decisionDelay = 0.55f;

    [Header("Easy Tuning")]
    [SerializeField, Range(0f, 1f)] private float easySupportChance = 0.5f;
    [SerializeField, Min(0f)] private float easyRandomness = 20f;

    [Header("Hard and Insane Tuning")]
    [SerializeField, Min(0f)] private float killBonus = 10f;
    [SerializeField, Min(0f)] private float deathPenalty = 8f;
    [SerializeField, Min(0f)] private float blockWeight = 1.5f;
    [SerializeField, Min(0f)] private float directAttackWeight = 2f;

    public AIDifficulty Difficulty => difficulty;

    /// <summary>For UI buttons: 0 = Easy, 1 = Normal, 2 = Hard, 3 = Insane.</summary>
    public void SetDifficulty(int level)
    {
        difficulty = (AIDifficulty)Mathf.Clamp(level, 0, 3);
    }

    // ======================================================================
    // Turn planning
    // ======================================================================

    public IEnumerator PlayTurn(int componentPlays, Transform playerSlots, BattleTurnManager turnManager)
    {
        yield return PlayComponents(componentPlays, playerSlots);
        yield return PlaySupport(turnManager, playerSlots);
    }

    private IEnumerator PlayComponents(int playLimit, Transform playerSlots)
    {
        int playsMade = 0;
        while (playsMade < playLimit)
        {
            FindBestMove(playerSlots, out DraggableCard card, out Transform lane);
            if (card == null || lane == null)
                yield break;

            yield return new WaitForSeconds(decisionDelay);

            // A lane can become occupied during the delay, so recheck before placing.
            if (GetCardInSlot(lane) != null)
                continue;

            PlayCardIntoLane(card, lane);
            playsMade++;
        }
    }

    // Every difficulty plays at most one support card per turn.
    private IEnumerator PlaySupport(BattleTurnManager turnManager, Transform playerSlots)
    {
        if (difficulty == AIDifficulty.Easy && Random.value > easySupportChance)
            yield break;

        FindSupportMove(playerSlots, out DraggableCard support, out DraggableCard target, out bool targetIsPlayer);
        if (support == null || target == null)
            yield break;

        yield return new WaitForSeconds(decisionDelay * 0.6f);
        turnManager.UseSupportCard(support, target, false, targetIsPlayer);
    }

    public bool AllSlotsFilled()
    {
        if (opponentSlots == null || opponentSlots.Length == 0)
            return false;

        foreach (Transform slot in opponentSlots)
        {
            if (slot != null && GetCardInSlot(slot) == null)
                return false;
        }

        return true;
    }

    // ======================================================================
    // Component placement decisions
    // ======================================================================

    private void FindBestMove(Transform playerSlots, out DraggableCard bestCard, out Transform bestLane)
    {
        bestCard = null;
        bestLane = null;

        if (opponentSlots == null)
            return;

        float bestScore = float.NegativeInfinity;
        List<DraggableCard> handCards = GetCardsInHand();

        for (int laneIndex = 0; laneIndex < opponentSlots.Length; laneIndex++)
        {
            Transform lane = opponentSlots[laneIndex];
            if (lane == null || GetCardInSlot(lane) != null)
                continue;

            CardDisplay enemy = GetPlayerComponent(playerSlots, laneIndex);
            foreach (DraggableCard card in handCards)
            {
                CardDisplay own = GetCardDisplay(card);
                if (own == null || own.Data == null || own.Data.cardType != CardType.Component)
                    continue;

                float score = ScoreMove(own, enemy);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCard = card;
                    bestLane = lane;
                }
            }
        }
    }

    private float ScoreMove(CardDisplay own, CardDisplay enemy)
    {
        CardData enemyData = enemy != null ? enemy.Data : null;

        switch (difficulty)
        {
            case AIDifficulty.Easy:
                // Mostly random, with a slight preference for stronger cards.
                return GetBaseScore(own.Data) * 0.3f + Random.Range(0f, easyRandomness);

            case AIDifficulty.Hard:
                return ScoreHardMove(own, enemy) + Random.Range(0f, 0.05f);

            case AIDifficulty.Insane:
                return ScoreInsaneMove(own, enemy);

            default:
                return ScoreNormalMove(own, enemy, enemyData) + Random.Range(0f, 0.2f);
        }
    }

    private static float GetBaseScore(CardData card)
    {
        return card.attack * 2f + card.defense + card.health * 0.5f;
    }

    private static float ScoreNormalMove(CardDisplay own, CardDisplay enemyDisplay, CardData enemy)
    {
        float score = own.CurrentAttack * 1.8f + own.CurrentDefense * 1.2f +
                      own.CurrentHealth * 0.6f + own.CurrentSpeed * 0.35f +
                      own.CurrentPierce * 1.25f + own.CurrentShield * 0.8f;
        if (enemy == null)
            return score;

        int damageDealt = Mathf.Max(0, own.CurrentAttack -
            (enemyDisplay != null
                ? enemyDisplay.GetEffectiveDefenseAgainst(own)
                : Mathf.Max(0, enemy.defense - own.CurrentPierce)));
        int damageTaken = enemyDisplay != null
            ? GetSimulatedDamage(enemyDisplay, own)
            : Mathf.Max(0, enemy.attack - own.CurrentDefense);
        return score + damageDealt * 1.5f - damageTaken;
    }

    // Looks at current stats, passives, speed, shields, stun, and blocking.
    private float ScoreHardMove(CardDisplay own, CardDisplay enemy)
    {
        float score = ScoreCardStats(own);
        int ownAttack = own.CurrentAttack;

        if (enemy == null)
        {
            return score + ownAttack * directAttackWeight +
                   ScoreNewTeamPassive(
                       own, CountDeployedComponents(opponentSlots));
        }

        int enemyAttack = enemy.CurrentAttack;

        int damageDealt = GetSimulatedDamage(own, enemy);
        int damageTaken = enemy.IsStunned ? 0 : GetSimulatedDamage(enemy, own);

        bool canKill = damageDealt >= enemy.CurrentHealth + enemy.CurrentShield;
        bool canDie = damageTaken >= own.CurrentHealth + own.CurrentShield;

        // The faster card can destroy the slower one before it strikes back.
        if (canKill && own.CurrentSpeed > enemy.CurrentSpeed)
            canDie = false;
        else if (canDie && enemy.CurrentSpeed > own.CurrentSpeed)
            canKill = false;

        // Blocking stops this card from hitting the motherboard directly.
        int blockedDamage = enemy.IsStunned
            ? 0
            : enemyAttack;

        score += damageDealt * 1.5f - damageTaken + blockedDamage * blockWeight;
        score += ScoreNewTeamPassive(
            own, CountDeployedComponents(opponentSlots));
        if (canKill) score += killBonus;
        if (canDie) score -= deathPenalty;

        return score;
    }

    // Insane evaluates the exchange in speed order and values team passive auras
    // before choosing a lane. It deliberately has no random score noise.
    private float ScoreInsaneMove(CardDisplay own, CardDisplay enemy)
    {
        float score = ScoreCardStats(own);
        int activeAllies = CountDeployedComponents(opponentSlots);

        if (enemy == null)
        {
            score += own.CurrentAttack * directAttackWeight * 1.5f;
            score += ScoreNewTeamPassive(own, activeAllies);
            return score;
        }

        // The player attacks first on a speed tie, so the opponent needs a strict lead.
        bool ownActsFirst = own.CurrentSpeed > enemy.CurrentSpeed;
        int damageToEnemy = GetSimulatedDamage(own, enemy);
        int damageToOwn = enemy.IsStunned ? 0 : GetSimulatedDamage(enemy, own);
        bool enemyDiesFirst = damageToEnemy >= enemy.CurrentHealth + enemy.CurrentShield;
        bool ownDiesToCounter = damageToOwn >= own.CurrentHealth + own.CurrentShield;

        if (ownActsFirst && enemyDiesFirst)
            damageToOwn = 0;
        else if (!ownActsFirst && ownDiesToCounter)
            damageToEnemy = 0;

        score += damageToEnemy * 2.2f - damageToOwn * 1.8f;
        if (damageToEnemy >= enemy.CurrentHealth + enemy.CurrentShield)
            score += killBonus * 1.5f;
        if (damageToOwn >= own.CurrentHealth + own.CurrentShield)
            score -= deathPenalty * 1.5f;

        // A blocker prevents an opponent component from hitting the motherboard.
        score += enemy.CurrentAttack * blockWeight * 1.5f;
        score += ScoreNewTeamPassive(own, activeAllies);
        return score;
    }

    private static float ScoreCardStats(CardDisplay card)
    {
        return card.CurrentAttack * 2f + card.CurrentDefense * 1.25f +
               card.CurrentHealth * 0.65f + card.CurrentSpeed * 0.45f +
               card.CurrentPierce * 1.4f + card.CurrentShield * 0.9f +
               ScoreTriggeredPassives(card.Data);
    }

    private static int GetSimulatedDamage(CardDisplay attacker, CardDisplay defender)
    {
        if (attacker == null || defender == null || attacker.IsStunned || defender.IsImmune)
            return 0;

        int effectiveDefense = defender.GetEffectiveDefenseAgainst(attacker);
        return Mathf.Max(0, attacker.CurrentAttack - effectiveDefense);
    }

    private float ScoreNewTeamPassive(CardDisplay card, int deployedCount)
    {
        if (card.Data == null || card.Data.passiveEffects == null ||
            HasReachedPassiveStackLimit(card.Data))
            return 0f;

        float score = 0f;
        int teamSizeAfterPlay = Mathf.Max(1, deployedCount + 1);

        foreach (PassiveEffectData effect in card.Data.passiveEffects)
        {
            if (effect == null ||
                effect.trigger != PassiveTrigger.WhileDeployed ||
                effect.amount <= 0)
                continue;

            int affectedComponents =
                effect.target == PassiveTarget.FriendlyTeam
                    ? teamSizeAfterPlay
                    : 1;
            score += effect.amount * GetPassiveActionWeight(effect.action) *
                     affectedComponents;
        }

        return score;
    }

    private bool HasReachedPassiveStackLimit(CardData data)
    {
        if (string.IsNullOrWhiteSpace(data.passiveStackGroup) ||
            data.passiveStackLimit <= 0 || opponentSlots == null)
            return false;

        string group = data.passiveStackGroup.Trim();
        int deployedSources = 0;
        foreach (Transform slot in opponentSlots)
        {
            CardDisplay display = GetCardDisplay(FindComponentCard(slot));
            if (display == null || display.Data == null ||
                display.Data.passiveEffects == null ||
                !string.Equals(
                    display.Data.passiveStackGroup?.Trim(),
                    group,
                    System.StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (PassiveEffectData effect in display.Data.passiveEffects)
            {
                if (effect != null &&
                    effect.trigger == PassiveTrigger.WhileDeployed &&
                    effect.amount > 0)
                {
                    deployedSources++;
                    break;
                }
            }
        }

        return deployedSources >= data.passiveStackLimit;
    }

    private static float ScoreTriggeredPassives(CardData data)
    {
        if (data == null || data.passiveEffects == null)
            return 0f;

        float score = 0f;
        foreach (PassiveEffectData effect in data.passiveEffects)
        {
            if (effect == null || effect.amount <= 0 ||
                effect.trigger == PassiveTrigger.WhileDeployed)
                continue;

            float activationEstimate = effect.maxActivations > 0
                ? Mathf.Min(effect.maxActivations, 2)
                : 1f;
            score += effect.amount * GetPassiveActionWeight(effect.action) *
                     activationEstimate * 0.55f;
        }

        return score;
    }

    private static float GetPassiveActionWeight(PassiveAction action)
    {
        return action switch
        {
            PassiveAction.AddAttack => 1.8f,
            PassiveAction.AddDefense => 1.2f,
            PassiveAction.AddMaxHealth => 0.5f,
            PassiveAction.AddSpeed => 0.45f,
            PassiveAction.AddPierce => 1.4f,
            PassiveAction.AddShield => 0.9f,
            PassiveAction.ReduceShield => 0.9f,
            PassiveAction.Heal => 0.65f,
            PassiveAction.Stun => 1.5f,
            PassiveAction.GrantImmunity => 1f,
            _ => 0f
        };
    }

    private static int CountDeployedComponents(Transform[] slots)
    {
        int count = 0;
        if (slots == null)
            return count;

        foreach (Transform slot in slots)
        {
            if (GetCardDisplay(FindComponentCard(slot)) != null)
                count++;
        }

        return count;
    }

    private static CardDisplay GetPlayerComponent(Transform playerSlots, int laneIndex)
    {
        if (playerSlots == null || laneIndex >= playerSlots.childCount)
            return null;

        return GetCardDisplay(FindComponentCard(playerSlots.GetChild(laneIndex)));
    }

    // ======================================================================
    // Support card decisions
    // ======================================================================

    // Easy and Normal consider one usable support; Hard and Insane compare all.
    private void FindSupportMove(Transform playerSlots, out DraggableCard bestSupport,
        out DraggableCard bestTarget, out bool targetIsPlayer)
    {
        bestSupport = null;
        bestTarget = null;
        targetIsPlayer = false;
        float bestValue = float.NegativeInfinity;

        foreach (DraggableCard card in GetCardsInHand())
        {
            CardData support = GetCardData(card);
            if (support == null || support.cardType != CardType.Support || support.supportEffect == SupportEffect.None)
                continue;

            bool targetsPlayer = support.supportEffect == SupportEffect.Stun;
            Transform[] slots = targetsPlayer ? GetChildSlots(playerSlots) : opponentSlots;

            DraggableCard target = FindBestTarget(support, slots, out float value);
            if (target != null && value > bestValue)
            {
                bestValue = value;
                bestSupport = card;
                bestTarget = target;
                targetIsPlayer = targetsPlayer;
            }

            if (difficulty == AIDifficulty.Easy || difficulty == AIDifficulty.Normal)
                break;
        }

        // Avoid spending a support on an effect with no real benefit.
        if (difficulty == AIDifficulty.Insane && bestValue <= 0f)
        {
            bestSupport = null;
            bestTarget = null;
        }
    }

    private DraggableCard FindBestTarget(CardData support, Transform[] slots, out float bestValue)
    {
        DraggableCard bestTarget = null;
        bestValue = float.NegativeInfinity;

        if (slots == null)
            return null;

        foreach (Transform lane in slots)
        {
            DraggableCard card = FindComponentCard(lane);
            CardDisplay display = GetCardDisplay(card);
            if (display == null || display.Data == null)
                continue;

            if (support.supportEffect == SupportEffect.Heal &&
                display.CurrentHealth >= display.CurrentMaxHealth)
                continue;

            // Skilled modes do not waste a stun on a card that is already stunned.
            if ((difficulty == AIDifficulty.Hard || difficulty == AIDifficulty.Insane) &&
                support.supportEffect == SupportEffect.Stun && display.IsStunned)
                continue;

            float value = ScoreTarget(support, display);
            if (value > bestValue)
            {
                bestValue = value;
                bestTarget = card;
            }
        }

        return bestTarget;
    }

    private float ScoreTarget(CardData support, CardDisplay target)
    {
        switch (difficulty)
        {
            case AIDifficulty.Easy:
                return Random.value;

            case AIDifficulty.Hard:
                // Card value comes first; target strength helps choose between targets.
                return ScoreSupportValue(support, target) +
                       ScoreSupportTarget(support.supportEffect, target) * 0.1f;

            case AIDifficulty.Insane:
                return ScoreSupportValue(support, target) * 2f +
                       ScoreSupportTarget(support.supportEffect, target) * 0.2f;

            default:
                return ScoreSupportTarget(support.supportEffect, target) + Random.Range(0f, 0.1f);
        }
    }

    private static float ScoreSupportTarget(SupportEffect effect, CardDisplay card)
    {
        return effect switch
        {
            SupportEffect.Heal => card.CurrentMaxHealth - card.CurrentHealth,
            SupportEffect.AttackBuff => card.CurrentAttack * 2f,
            SupportEffect.DefenseBuff => card.CurrentDefense * 2f,
            SupportEffect.HealAndBuff => card.CurrentMaxHealth - card.CurrentHealth + card.CurrentAttack,
            SupportEffect.SpeedBuff => card.CurrentSpeed * 2f,
            SupportEffect.Stun => card.CurrentAttack * 2f + card.CurrentSpeed,
            SupportEffect.Shield => card.CurrentHealth - card.CurrentShield,
            _ => -1f
        };
    }

    // Rough worth of each effect, used by Hard to compare different support cards.
    private static float ScoreSupportValue(CardData support, CardDisplay target)
    {
        float amount = support.supportAmount;
        float missingHealth = Mathf.Max(0, target.CurrentMaxHealth - target.CurrentHealth);

        return support.supportEffect switch
        {
            SupportEffect.Heal => Mathf.Min(missingHealth, amount) * 2f,
            SupportEffect.AttackBuff => amount * 3f,
            SupportEffect.DefenseBuff => amount * 2.5f,
            SupportEffect.HealAndBuff => Mathf.Min(missingHealth, amount) + amount * 2f,
            SupportEffect.SpeedBuff => amount * 1.5f,
            SupportEffect.Stun => target.CurrentAttack * 2f,
            SupportEffect.Shield => amount * 2f,
            _ => 0f
        };
    }

    // ======================================================================
    // Board and card lookup helpers
    // ======================================================================

    private List<DraggableCard> GetCardsInHand()
    {
        List<DraggableCard> cards = new List<DraggableCard>();
        if (opponentHand == null)
            return cards;

        foreach (Transform handSlot in opponentHand)
        {
            DraggableCard card = GetCardInSlot(handSlot);
            if (card != null)
                cards.Add(card);
        }

        return cards;
    }

    private static Transform[] GetChildSlots(Transform root)
    {
        if (root == null)
            return null;

        Transform[] slots = new Transform[root.childCount];
        for (int i = 0; i < root.childCount; i++)
            slots[i] = root.GetChild(i);

        return slots;
    }

    private static void PlayCardIntoLane(DraggableCard card, Transform lane)
    {
        RectTransform rect = card.GetComponent<RectTransform>();
        if (rect == null)
            return;

        rect.SetParent(lane, false);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;

        CardFlip flip = card.GetComponent<CardFlip>();
        if (flip != null)
            flip.SetFaceDown(false);

        CardData data = GetCardData(card);
        string cardName = data != null ? data.cardName : card.name;
        Debug.Log($"Opponent played {cardName} in lane {lane.GetSiblingIndex() + 1}.");
    }

    private static DraggableCard FindComponentCard(Transform lane)
    {
        if (lane == null)
            return null;

        foreach (DraggableCard card in lane.GetComponentsInChildren<DraggableCard>(true))
        {
            CardData data = GetCardData(card);
            if (data != null && data.cardType == CardType.Component)
                return card;
        }

        return null;
    }

    private static DraggableCard GetCardInSlot(Transform slot)
    {
        return slot != null ? slot.GetComponentInChildren<DraggableCard>(true) : null;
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
