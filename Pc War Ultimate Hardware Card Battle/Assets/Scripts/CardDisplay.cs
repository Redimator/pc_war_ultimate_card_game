
using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class CardDisplay : MonoBehaviour
{
    private const float FeedbackDuration = 0.24f;
    private const float FeedbackStrength = 0.78f;
    private const int SsdMaxStacks = 10;

    public TMP_Text nameText;
    public TMP_Text attackText;
    public TMP_Text defenseText;
    public TMP_Text healthText;

    public CardData Data { get; private set; }
    public int CurrentAttack { get; private set; }
    public int CurrentDefense { get; private set; }
    public int CurrentHealth { get; private set; }
    public int CurrentMaxHealth { get; private set; }
    public int CurrentSpeed { get; private set; }
    public int CurrentShield { get; private set; }
    public int CurrentPierce { get; private set; }
    public int StunRounds { get; private set; }
    public int ImmunityRounds { get; private set; }
    public bool IsStunned => StunRounds > 0;
    public bool IsImmune => ImmunityRounds > 0;

    private Graphic[] cardGraphics;
    private Color[] originalGraphicColors;
    private Coroutine feedbackCoroutine;

    private bool hddImmunityUsed;
    private bool immunityTriggeredThisRound;
    private bool deploymentPassiveApplied;
    private bool ramSpeedBonusApplied;
    private int ssdAttackStacks;

    private void Awake()
    {
        CacheCardGraphics();
    }

    public void SetCardData(CardData data)
    {
        if (data == null)
            return;

        Data = data;
        CurrentAttack = data.attack;
        CurrentDefense = data.defense;
        CurrentMaxHealth = data.health;
        CurrentHealth = data.health;
        CurrentSpeed = data.speed;
        CurrentShield = 0;
        CurrentPierce = data.pierce;
        StunRounds = 0;
        ImmunityRounds = 0;

        hddImmunityUsed = false;
        immunityTriggeredThisRound = false;
        deploymentPassiveApplied = false;
        ramSpeedBonusApplied = false;
        ssdAttackStacks = 0;

        if (nameText != null)
            nameText.text = data.cardName;

        RefreshStats();
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, null, null);
    }

    public void TakeDamage(
        int amount,
        CardDisplay attacker,
        List<CardDisplay> friendlyCards)
    {
        amount = Mathf.Max(0, amount);

        if (amount == 0 || IsImmune)
            return;

        PlayVisualFeedback(new Color(1f, 0.28f, 0.24f));

        int absorbedByShield = Mathf.Min(CurrentShield, amount);
        CurrentShield -= absorbedByShield;
        CurrentHealth = Mathf.Max(
            0,
            CurrentHealth - (amount - absorbedByShield));

        if (attacker != null && Data != null)
        {
            if (Data.componentPassive == ComponentPassive.NetworkCard)
            {
                attacker.StunForRounds(1);
                HealLowestHealthAlly(friendlyCards, 2);
            }

            if (Data.componentPassive == ComponentPassive.Hdd &&
                !hddImmunityUsed)
            {
                hddImmunityUsed = true;
                ImmunityRounds = 1;
                immunityTriggeredThisRound = true;
            }
        }

        RefreshStats();
    }

    public void ApplySupport(SupportEffect effect, int amount)
    {
        amount = Mathf.Max(0, amount);
        PlayVisualFeedback(GetSupportColor(effect));

        switch (effect)
        {
            case SupportEffect.Heal:
                Heal(amount);
                break;

            case SupportEffect.AttackBuff:
                CurrentAttack += amount;
                break;

            case SupportEffect.DefenseBuff:
                CurrentDefense += amount;
                break;

            case SupportEffect.HealAndBuff:
                Heal(amount);
                CurrentAttack += Mathf.Max(1, amount / 2);
                break;

            case SupportEffect.SpeedBuff:
                CurrentSpeed += amount;
                break;

            case SupportEffect.Stun:
                StunForRounds(Mathf.Max(1, amount));
                break;

            case SupportEffect.Shield:
                CurrentShield += amount;
                break;
        }

        RefreshStats();
    }

    public void Heal(int amount)
    {
        CurrentHealth = Mathf.Min(
            CurrentMaxHealth,
            CurrentHealth + Mathf.Max(0, amount));

        RefreshStats();
    }

    public void StunForRounds(int rounds)
    {
        StunRounds = Mathf.Max(StunRounds, Mathf.Max(1, rounds));
        RefreshStats();
    }

    public void ReduceShield(int amount)
    {
        CurrentShield = Mathf.Max(0, CurrentShield - Mathf.Max(0, amount));
        RefreshStats();
    }

    public void AddStats(
        int attack = 0,
        int defense = 0,
        int health = 0,
        int speed = 0,
        int shield = 0,
        int pierce = 0)
    {
        CurrentAttack += attack;
        CurrentDefense += defense;
        CurrentMaxHealth += health;
        CurrentHealth += health;
        CurrentSpeed += speed;
        CurrentShield += shield;
        CurrentPierce += pierce;

        RefreshStats();
    }

    public void ApplyDeploymentPassive(
        List<CardDisplay> friendlyCards,
        CardDisplay sameLaneOpponent,
        bool applyGpuTeamBonus,
        bool applyPsuTeamBonus)
    {
        if (Data == null || deploymentPassiveApplied)
            return;

        deploymentPassiveApplied = true;

        switch (Data.componentPassive)
        {
            case ComponentPassive.GpuTeamBoost:
                if (applyGpuTeamBonus && friendlyCards != null)
                {
                    foreach (CardDisplay card in friendlyCards)
                    {
                        if (card != null && card.Data != null)
                            card.AddStats(attack: 6);
                    }

                    AddStats(speed: 2, pierce: 3);
                }
                break;

            case ComponentPassive.PsuPower:
                if (applyPsuTeamBonus && friendlyCards != null)
                {
                    foreach (CardDisplay card in friendlyCards)
                    {
                        if (card != null && card.Data != null)
                            card.AddStats(0, 0, 6, 0, 5, 0);
                    }
                }
                break;

            case ComponentPassive.Hdd:
                AddStats(0, 0, 5, 0, 12, 0);

                if (sameLaneOpponent != null)
                    sameLaneOpponent.ReduceShield(5);
                break;

            case ComponentPassive.Ssd:
                AddStats(5, 0, 0, 10, 0, 0);
                break;
        }
    }

    public void SetRamSpeedBonus(bool active)
    {
        if (Data == null)
            return;

        if (ramSpeedBonusApplied == active)
            return;

        CurrentSpeed += active ? 4 : -4;
        ramSpeedBonusApplied = active;

        RefreshStats();
    }

    public void RegisterResolvedAttack()
    {
        if (Data == null ||
            Data.componentPassive != ComponentPassive.Ssd ||
            ssdAttackStacks >= SsdMaxStacks)
            return;

        ssdAttackStacks++;
        CurrentAttack += 2;

        RefreshStats();
    }

    public int GetEffectiveDefenseAgainst(CardDisplay attacker)
    {
        int pierce = attacker != null ? attacker.CurrentPierce : 0;
        return Mathf.Max(0, CurrentDefense - pierce);
    }

    public void PlayAttackEffect()
    {
        PlayVisualFeedback(new Color(1f, 0.68f, 0.2f));
    }

    public void EndCombatRound()
    {
        if (StunRounds > 0)
            StunRounds--;

        if (ImmunityRounds > 0)
        {
            if (immunityTriggeredThisRound)
            {
                immunityTriggeredThisRound = false;
            }
            else
            {
                ImmunityRounds--;
            }
        }

        RefreshStats();
    }

    private static void HealLowestHealthAlly(
        List<CardDisplay> friendlyCards,
        int amount)
    {
        if (friendlyCards == null)
            return;

        CardDisplay lowest = null;

        foreach (CardDisplay card in friendlyCards)
        {
            if (card == null || card.Data == null || card.CurrentHealth <= 0)
                continue;

            if (card.CurrentHealth >= card.CurrentMaxHealth)
                continue;

            if (lowest == null ||
                card.CurrentHealth < lowest.CurrentHealth)
            {
                lowest = card;
            }
        }

        lowest?.Heal(amount);
    }

    private void RefreshStats()
    {
        if (attackText != null)
            attackText.text = CurrentAttack.ToString();

        if (defenseText != null)
            defenseText.text = CurrentDefense.ToString();

        if (healthText != null)
            healthText.text = CurrentHealth.ToString();
    }

    private void CacheCardGraphics()
    {
        cardGraphics = GetComponentsInChildren<Graphic>(true);
        originalGraphicColors = new Color[cardGraphics.Length];

        for (int i = 0; i < cardGraphics.Length; i++)
            originalGraphicColors[i] = cardGraphics[i].color;
    }

    private void PlayVisualFeedback(Color effectColor)
    {
        if (cardGraphics == null)
            CacheCardGraphics();

        if (feedbackCoroutine != null)
            StopCoroutine(feedbackCoroutine);

        RestoreGraphicColors();
        feedbackCoroutine = StartCoroutine(FlashCard(effectColor));
    }

    private IEnumerator FlashCard(Color effectColor)
    {
        float elapsed = 0f;

        while (elapsed < FeedbackDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / FeedbackDuration);
            float strength = Mathf.Sin(progress * Mathf.PI) * FeedbackStrength;

            for (int i = 0; i < cardGraphics.Length; i++)
            {
                if (cardGraphics[i] != null)
                {
                    cardGraphics[i].color = Color.Lerp(
                        originalGraphicColors[i],
                        effectColor,
                        strength);
                }
            }

            yield return null;
        }

        RestoreGraphicColors();
        feedbackCoroutine = null;
    }

    private void RestoreGraphicColors()
    {
        if (cardGraphics == null || originalGraphicColors == null)
            return;

        for (int i = 0; i < cardGraphics.Length; i++)
        {
            if (cardGraphics[i] != null)
                cardGraphics[i].color = originalGraphicColors[i];
        }
    }

    private static Color GetSupportColor(SupportEffect effect)
    {
        return effect switch
        {
            SupportEffect.Stun => new Color(1f, 0.55f, 0.25f),
            SupportEffect.SpeedBuff => new Color(0.25f, 0.8f, 1f),
            _ => new Color(0.35f, 1f, 0.55f)
        };
    }
}
