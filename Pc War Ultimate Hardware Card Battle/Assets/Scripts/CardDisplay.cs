
using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class CardDisplay : MonoBehaviour
{
    private const float FeedbackDuration = 0.24f;
    private const float FeedbackStrength = 0.78f;

    [Header("Star Upgrade Display")]
    [SerializeField] private RectTransform starHolder;
    [SerializeField] private Image starFillImage;
    [Tooltip("Extra gap between star holders as a fraction of their parent height.")]
    [SerializeField, Range(0f, 0.05f)] private float starSpacing = 0.01f;
    [SerializeField, Min(0.05f)] private float starPopDuration = 0.22f;
    [SerializeField, Min(1f)] private float starPopScale = 1.3f;

    public const int MaximumStarLevel = 5;

    [Header("Shield Visual")]
    [SerializeField] private Material shieldEffectMaterial;
    [SerializeField] private Color shieldEffectColor =
        new Color(0.18f, 0.82f, 1f, 1f);
    [SerializeField, Range(0.01f, 0.2f)] private float shieldCornerRadius = 0.075f;
    [SerializeField, Range(0.01f, 0.1f)] private float shieldRimThickness = 0.035f;
    [SerializeField, Range(0f, 1f)] private float shieldRimOpacity = 0.82f;
    [SerializeField, Range(0f, 0.5f)] private float shieldSurfaceOpacity = 0.08f;
    [SerializeField, Min(0f)] private float shieldFlowSpeed = 0.9f;

    [Header("Stun and Immunity Visuals")]
    [SerializeField] private Color stunDimColor =
        new Color(0.02f, 0.025f, 0.08f, 0.52f);
    [SerializeField] private Sprite stunIcon;
    [SerializeField] private Vector2 stunIconSize = new Vector2(44f, 44f);
    [SerializeField] private Material immunityEffectMaterial;
    [SerializeField] private Color immunityEffectColor =
        new Color(0.55f, 0.9f, 1f, 0.72f);
    [SerializeField, Range(0.01f, 0.2f)] private float immunityCornerRadius = 0.075f;
    [SerializeField, Range(0f, 0.4f)] private float immunitySurfaceOpacity = 0.13f;
    [SerializeField, Range(0f, 1f)] private float immunityEdgeOpacity = 0.34f;
    [SerializeField, Min(0f)] private float immunityFlowSpeed = 0.55f;
    [SerializeField] private Sprite immunityEyeIcon;
    [SerializeField] private Vector2 immunityIconSize = new Vector2(54f, 36f);
    [SerializeField, Min(0f)] private float combinedStatusIconOffset = 16f;

    [Header("Floating Combat Text")]
    [SerializeField] private bool showFloatingCombatText = true;
    [SerializeField] private Color damageTextColor =
        new Color(1f, 0.28f, 0.32f, 1f);
    [SerializeField] private Color healTextColor =
        new Color(0.34f, 1f, 0.55f, 1f);
    [SerializeField] private Color shieldTextColor =
        new Color(0.2f, 0.86f, 1f, 1f);
    [SerializeField] private Color stunTextColor =
        new Color(0.78f, 0.48f, 1f, 1f);
    [SerializeField] private Color immunityTextColor =
        new Color(0.62f, 0.96f, 1f, 1f);
    [SerializeField, Min(8f)] private float floatingTextFontSize = 20f;
    [SerializeField, Min(0.2f)] private float floatingTextDuration = 0.9f;
    [SerializeField, Min(0f)] private float floatingTextRise = 48f;
    [SerializeField] private float floatingTextStartHeight = 12f;
    [SerializeField, Min(24f)] private float floatingTextSlotSpacing = 34f;
    [SerializeField, Range(0.2f, 1f)] private float floatingTextStartScale = 0.6f;
    [SerializeField, Min(1f)] private float floatingTextOvershootScale = 1.18f;
    [SerializeField, Min(0.05f)] private float floatingTextPopDuration = 0.18f;

    [Header("Speed Buff Visual")]
    [SerializeField] private bool showSpeedBuffParticles = true;
    [SerializeField] private Color speedBuffEffectColor =
        new Color(0.38f, 1f, 0.48f, 1f);
    [SerializeField, Range(1, 8)] private int speedBuffParticleCount = 5;
    [SerializeField, Min(0.15f)] private float speedBuffParticleDuration = 0.85f;
    [SerializeField, Min(0f)] private float speedBuffParticleRise = 78f;
    [SerializeField, Min(8f)] private float speedBuffParticleFontSize = 34f;
    [SerializeField, Min(0f)] private float speedBuffParticleSpread = 64f;

    public TMP_Text nameText;
    public TMP_Text attackText;
    public TMP_Text defenseText;
    public TMP_Text healthText;

    public CardData Data { get; private set; }
    public int StarLevel { get; private set; } = 1;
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
    private Image shieldEffectImage;
    private Material shieldMaterialInstance;
    private Image stunDimImage;
    private Image stunIconImage;
    private RectTransform stunIconRect;
    private Image immunityEffectImage;
    private Image immunityIconImage;
    private RectTransform immunityIconRect;
    private Material immunityMaterialInstance;

    private bool immunityTriggeredThisRound;
    private int deploymentAuraAttack;
    private int deploymentAuraDefense;
    private int deploymentAuraMaxHealth;
    private int deploymentAuraSpeed;
    private int deploymentAuraPierce;
    private int deploymentAuraShieldValue;
    private int deploymentAuraShieldRemaining;
    private bool deploymentHealthGranted;
    private int[] passiveActivationCounts = new int[0];
    private int supportAttackBonus;
    private int supportDefenseBonus;
    private int supportSpeedBonus;
    private int supportShieldAdded;
    private int supportHealthRestored;
    private readonly List<string> supportCardsUsed = new List<string>();
    private readonly HashSet<int> activeFloatingTextSlots = new HashSet<int>();
    private int passiveAttackChange;
    private int passiveDefenseChange;
    private int passiveMaxHealthChange;
    private int passiveSpeedChange;
    private int passiveShieldChange;
    private int passivePierceChange;
    private int passiveHealthRestored;
    private readonly List<RectTransform> extraStarHolders =
        new List<RectTransform>();

    public int SupportAttackBonus => supportAttackBonus;
    public int SupportDefenseBonus => supportDefenseBonus;
    public int SupportSpeedBonus => supportSpeedBonus;
    public int SupportShieldAdded => supportShieldAdded;
    public int SupportHealthRestored => supportHealthRestored;
    public IReadOnlyList<string> SupportCardsUsed => supportCardsUsed;
    public int PassiveAttackChange => passiveAttackChange;
    public int PassiveDefenseChange => passiveDefenseChange;
    public int PassiveMaxHealthChange => passiveMaxHealthChange;
    public int PassiveSpeedChange => passiveSpeedChange;
    public int PassiveShieldChange => passiveShieldChange;
    public int PassivePierceChange => passivePierceChange;
    public int PassiveHealthRestored => passiveHealthRestored;

    private void Awake()
    {
        FindStarDisplay();
        CacheCardGraphics();
        CreateShieldEffect();
        CreateStatusEffects();
        KeepStarHoldersInFront();
    }

    private void OnDestroy()
    {
        DestroyRuntimeMaterial(shieldMaterialInstance);
        DestroyRuntimeMaterial(immunityMaterialInstance);
    }

    public void SetCardData(CardData data)
    {
        if (data == null)
            return;

        Data = data;
        StarLevel = 1;
        ResetStarDisplay();
        CurrentAttack = data.attack;
        CurrentDefense = data.defense;
        CurrentMaxHealth = data.health;
        CurrentHealth = data.health;
        CurrentSpeed = data.speed;
        CurrentShield = 0;
        CurrentPierce = data.pierce;
        StunRounds = 0;
        ImmunityRounds = 0;

        immunityTriggeredThisRound = false;
        deploymentAuraAttack = 0;
        deploymentAuraDefense = 0;
        deploymentAuraMaxHealth = 0;
        deploymentAuraSpeed = 0;
        deploymentAuraPierce = 0;
        deploymentAuraShieldValue = 0;
        deploymentAuraShieldRemaining = 0;
        deploymentHealthGranted = false;
        passiveActivationCounts = data.passiveEffects != null
            ? new int[data.passiveEffects.Count]
            : new int[0];
        supportAttackBonus = 0;
        supportDefenseBonus = 0;
        supportSpeedBonus = 0;
        supportShieldAdded = 0;
        supportHealthRestored = 0;
        supportCardsUsed.Clear();
        passiveAttackChange = 0;
        passiveDefenseChange = 0;
        passiveMaxHealthChange = 0;
        passiveSpeedChange = 0;
        passiveShieldChange = 0;
        passivePierceChange = 0;
        passiveHealthRestored = 0;

        if (nameText != null)
            nameText.text = data.cardName;

        RefreshStats();
    }

    /// <summary>Raises this component by one star and applies its card-data gains.</summary>
    public bool TryUpgradeStarLevel()
    {
        if (Data == null || Data.cardType != CardType.Component ||
            StarLevel >= MaximumStarLevel)
        {
            return false;
        }

        CurrentAttack += Mathf.Max(0, Data.starAttackGain);
        CurrentDefense += Mathf.Max(0, Data.starDefenseGain);

        int healthGain = Mathf.Max(0, Data.starHealthGain);
        CurrentMaxHealth += healthGain;
        CurrentHealth = Mathf.Min(CurrentMaxHealth, CurrentHealth + healthGain);

        CurrentSpeed += Mathf.Max(0, Data.starSpeedGain);
        CurrentPierce += Mathf.Max(0, Data.starPierceGain);
        StarLevel++;

        AddStarHolder(StarLevel);
        PlayVisualFeedback(new Color(1f, 0.78f, 0.24f));
        ShowFloatingFeedback($"STAR LEVEL {StarLevel}", new Color(1f, 0.82f, 0.32f));
        RefreshStats();
        return true;
    }

    private void FindStarDisplay()
    {
        if (starHolder == null)
        {
            Transform holder = transform.Find("StarHolder");
            if (holder == null)
            {
                foreach (RectTransform child in GetComponentsInChildren<RectTransform>(true))
                {
                    if (child.name == "StarHolder")
                    {
                        holder = child;
                        break;
                    }
                }
            }

            starHolder = holder as RectTransform;
        }

        if (starFillImage == null && starHolder != null)
        {
            Transform fill = starHolder.Find("StarFill");
            if (fill == null)
                fill = starHolder.Find("Star");
            if (fill == null)
                fill = starHolder.GetComponentInChildren<Image>(true)?.transform;

            if (fill != null)
                starFillImage = fill.GetComponent<Image>();
        }
    }

    private void ResetStarDisplay()
    {
        foreach (RectTransform extraHolder in extraStarHolders)
        {
            if (extraHolder != null)
                Destroy(extraHolder.gameObject);
        }

        extraStarHolders.Clear();

        if (starHolder == null)
            return;

        bool isComponent = Data != null && Data.cardType == CardType.Component;
        starHolder.gameObject.SetActive(isComponent);

        if (starFillImage != null)
        {
            starFillImage.enabled = true;
            starFillImage.raycastTarget = false;
            starFillImage.gameObject.SetActive(isComponent);
        }
    }

    private void AddStarHolder(int level)
    {
        if (starHolder == null)
            return;

        RectTransform newHolder = Instantiate(
            starHolder,
            starHolder.parent,
            false);
        newHolder.name = $"StarHolder_{level}";
        float verticalOffset = GetStarStepInParentSpace() * (level - 1);
        newHolder.anchorMin = starHolder.anchorMin + Vector2.down * verticalOffset;
        newHolder.anchorMax = starHolder.anchorMax + Vector2.down * verticalOffset;
        newHolder.anchoredPosition = starHolder.anchoredPosition;
        newHolder.sizeDelta = starHolder.sizeDelta;
        newHolder.localScale = Vector3.zero;
        newHolder.gameObject.SetActive(true);

        Image fill = FindStarFill(newHolder);
        if (fill != null)
        {
            fill.enabled = true;
            fill.raycastTarget = false;
            fill.gameObject.SetActive(true);
        }

        extraStarHolders.Add(newHolder);
        KeepStarHoldersInFront();
        StartCoroutine(AnimateStarPop(newHolder));
    }

    private float GetStarStepInParentSpace()
    {
        RectTransform parentRect = starHolder.parent as RectTransform;
        float parentHeight = parentRect != null
            ? parentRect.rect.height
            : 0f;
        float holderHeight = parentHeight > Mathf.Epsilon
            ? starHolder.rect.height / parentHeight
            : Mathf.Abs(starHolder.anchorMax.y - starHolder.anchorMin.y);

        return holderHeight + starSpacing;
    }

    private void KeepStarHoldersInFront()
    {
        if (starHolder == null)
            return;

        starHolder.SetAsLastSibling();
        foreach (RectTransform extraHolder in extraStarHolders)
        {
            if (extraHolder != null)
                extraHolder.SetAsLastSibling();
        }
    }

    private Image FindStarFill(RectTransform holder)
    {
        if (holder == starHolder)
            return starFillImage;

        Transform fill = holder.Find("StarFill");
        if (fill == null)
            fill = holder.Find("Star");
        if (fill == null)
            fill = holder.GetComponentInChildren<Image>(true)?.transform;

        return fill != null ? fill.GetComponent<Image>() : null;
    }

    private IEnumerator AnimateStarPop(RectTransform star)
    {
        if (star == null)
            yield break;

        Vector3 targetScale = starHolder != null
            ? starHolder.localScale
            : Vector3.one;
        float duration = Mathf.Max(0.05f, starPopDuration);
        float elapsed = 0f;

        while (elapsed < duration && star != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float scale = progress < 0.7f
                ? Mathf.Lerp(0f, starPopScale, progress / 0.7f)
                : Mathf.Lerp(starPopScale, 1f, (progress - 0.7f) / 0.3f);
            star.localScale = targetScale * scale;
            yield return null;
        }

        if (star != null)
            star.localScale = targetScale;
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

        if (amount == 0)
            return;

        if (IsImmune)
        {
            ShowFloatingFeedback("IMMUNE", immunityTextColor);
            return;
        }

        PlayVisualFeedback(new Color(1f, 0.28f, 0.24f));

        int absorbedByShield = Mathf.Min(CurrentShield, amount);
        CurrentShield -= absorbedByShield;
        TrackDeploymentShieldDamage(absorbedByShield);
        int healthBeforeDamage = CurrentHealth;
        CurrentHealth = Mathf.Max(
            0,
            CurrentHealth - (amount - absorbedByShield));
        int healthDamage = healthBeforeDamage - CurrentHealth;

        if (healthDamage > 0)
            ShowFloatingFeedback($"-{healthDamage} HP", damageTextColor);

        if (absorbedByShield > 0)
            ShowFloatingFeedback(
                $"-{absorbedByShield} SHIELD", shieldTextColor);

        if (attacker != null)
            TriggerPassiveEffects(PassiveTrigger.WhenHit, attacker, friendlyCards);

        RefreshStats();
    }

    public void ApplySupport(
        SupportEffect effect,
        int amount,
        string supportCardName = null)
    {
        amount = Mathf.Max(0, amount);
        PlayVisualFeedback(GetSupportColor(effect));

        if (!string.IsNullOrWhiteSpace(supportCardName))
            supportCardsUsed.Add(supportCardName);

        switch (effect)
        {
            case SupportEffect.Heal:
            {
                int healthBeforeHeal = CurrentHealth;
                Heal(amount);
                supportHealthRestored += CurrentHealth - healthBeforeHeal;
                break;
            }

            case SupportEffect.AttackBuff:
                CurrentAttack += amount;
                supportAttackBonus += amount;
                break;

            case SupportEffect.DefenseBuff:
                CurrentDefense += amount;
                supportDefenseBonus += amount;
                break;

            case SupportEffect.HealAndBuff:
            {
                int healthBeforeBuff = CurrentHealth;
                Heal(amount);
                supportHealthRestored += CurrentHealth - healthBeforeBuff;
                int attackBonus = Mathf.Max(1, amount / 2);
                CurrentAttack += attackBonus;
                supportAttackBonus += attackBonus;
                break;
            }

            case SupportEffect.SpeedBuff:
                CurrentSpeed += amount;
                supportSpeedBonus += amount;
                if (amount > 0)
                    ShowSpeedBuffEffect(amount);
                break;

            case SupportEffect.Stun:
                StunForRounds(Mathf.Max(1, amount));
                break;

            case SupportEffect.Shield:
                CurrentShield += amount;
                supportShieldAdded += amount;
                if (amount > 0)
                    ShowFloatingFeedback($"+{amount} SHIELD", shieldTextColor);
                break;
        }

        RefreshStats();
    }

    public void Heal(int amount)
    {
        int healthBeforeHeal = CurrentHealth;
        CurrentHealth = Mathf.Min(
            CurrentMaxHealth,
            CurrentHealth + Mathf.Max(0, amount));

        int healthRestored = CurrentHealth - healthBeforeHeal;
        if (healthRestored > 0)
            ShowFloatingFeedback($"+{healthRestored} HP", healTextColor);

        RefreshStats();
    }

    public void StunForRounds(int rounds)
    {
        int updatedRounds = Mathf.Max(StunRounds, Mathf.Max(1, rounds));
        if (updatedRounds > StunRounds)
            ShowFloatingFeedback("STUNNED", stunTextColor);

        StunRounds = updatedRounds;
        RefreshStats();
    }

    public void ReduceShield(int amount)
    {
        int shieldBefore = CurrentShield;
        CurrentShield = Mathf.Max(0, CurrentShield - Mathf.Max(0, amount));
        int shieldLost = shieldBefore - CurrentShield;
        if (shieldLost > 0)
            ShowFloatingFeedback($"-{shieldLost} SHIELD", shieldTextColor);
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

        if (speed > 0)
            ShowSpeedBuffEffect(speed);

        passiveAttackChange += attack;
        passiveDefenseChange += defense;
        passiveMaxHealthChange += health;
        passiveSpeedChange += speed;
        passiveShieldChange += shield;
        passivePierceChange += pierce;

        RefreshStats();
    }

    /// <summary>
    /// Updates stats granted by currently deployed passive sources. Replacing
    /// the aura removes the old contribution first, so repeated refreshes do
    /// not stack bonuses.
    /// </summary>
    public void SetDeploymentAuraStats(
        int attack,
        int defense,
        int maxHealth,
        int speed,
        int pierce,
        int shield)
    {
        if (Data == null)
            return;

        CurrentAttack = ApplyAuraDelta(
            ref deploymentAuraAttack, attack, CurrentAttack,
            ref passiveAttackChange);
        CurrentDefense = ApplyAuraDelta(
            ref deploymentAuraDefense, defense, CurrentDefense,
            ref passiveDefenseChange);
        int previousSpeed = CurrentSpeed;
        CurrentSpeed = ApplyAuraDelta(
            ref deploymentAuraSpeed, speed, CurrentSpeed,
            ref passiveSpeedChange);
        int speedGain = CurrentSpeed - previousSpeed;
        if (speedGain > 0)
            ShowSpeedBuffEffect(speedGain);
        CurrentPierce = ApplyAuraDelta(
            ref deploymentAuraPierce, pierce, CurrentPierce,
            ref passivePierceChange);

        int healthDelta = maxHealth - deploymentAuraMaxHealth;
        if (healthDelta != 0)
        {
            CurrentMaxHealth = Mathf.Max(1, CurrentMaxHealth + healthDelta);
            passiveMaxHealthChange += healthDelta;

            // Grant the temporary health once per card. Re-entering a slot
            // restores the max-health bonus without repeatedly healing it.
            if (healthDelta > 0 && !deploymentHealthGranted)
            {
                int healthBeforeGrant = CurrentHealth;
                CurrentHealth = Mathf.Min(
                    CurrentMaxHealth, CurrentHealth + healthDelta);
                int healthGranted = CurrentHealth - healthBeforeGrant;
                if (healthGranted > 0)
                    ShowFloatingFeedback($"+{healthGranted} HP", healTextColor);
                deploymentHealthGranted = true;
            }
            else
            {
                CurrentHealth = Mathf.Min(CurrentHealth, CurrentMaxHealth);
            }

            deploymentAuraMaxHealth = maxHealth;
        }

        if (shield != deploymentAuraShieldValue)
        {
            int shieldBeforeChange = CurrentShield;
            int shieldDelta = shield - deploymentAuraShieldValue;
            RemoveDeploymentShieldAura();
            deploymentAuraShieldValue = shield;
            ApplyDeploymentShieldAura(shield);
            passiveShieldChange += shieldDelta;

            int shieldChanged = CurrentShield - shieldBeforeChange;
            if (shieldChanged != 0)
            {
                string sign = shieldChanged > 0 ? "+" : "";
                ShowFloatingFeedback(
                    $"{sign}{shieldChanged} SHIELD", shieldTextColor);
            }
        }

        RefreshStats();
    }

    private static int ApplyAuraDelta(
        ref int previousAura,
        int nextAura,
        int currentStat,
        ref int passiveChange)
    {
        int delta = nextAura - previousAura;
        if (delta == 0)
            return currentStat;

        passiveChange += delta;
        previousAura = nextAura;
        return currentStat + delta;
    }

    private void RemoveDeploymentShieldAura()
    {
        if (deploymentAuraShieldRemaining > 0)
        {
            CurrentShield = Mathf.Max(
                0, CurrentShield - deploymentAuraShieldRemaining);
        }
        else if (deploymentAuraShieldRemaining < 0)
        {
            CurrentShield += -deploymentAuraShieldRemaining;
        }

        deploymentAuraShieldRemaining = 0;
    }

    private void ApplyDeploymentShieldAura(int shield)
    {
        if (shield > 0)
        {
            CurrentShield += shield;
            deploymentAuraShieldRemaining = shield;
        }
        else if (shield < 0)
        {
            int removed = Mathf.Min(CurrentShield, -shield);
            CurrentShield -= removed;
            deploymentAuraShieldRemaining = -removed;
        }
    }

    private void TrackDeploymentShieldDamage(int absorbed)
    {
        if (absorbed <= 0 || deploymentAuraShieldRemaining == 0)
            return;

        if (deploymentAuraShieldRemaining > 0)
        {
            deploymentAuraShieldRemaining = Mathf.Max(
                0, deploymentAuraShieldRemaining - absorbed);
        }
        else
        {
            deploymentAuraShieldRemaining = Mathf.Min(
                0, deploymentAuraShieldRemaining + absorbed);
        }
    }

    public void RegisterResolvedAttack(
        List<CardDisplay> friendlyCards,
        CardDisplay opponent)
    {
        TriggerPassiveEffects(
            PassiveTrigger.AfterAttack, opponent, friendlyCards);
    }

    private void TriggerPassiveEffects(
        PassiveTrigger trigger,
        CardDisplay opponent,
        List<CardDisplay> friendlyCards)
    {
        if (Data == null || Data.passiveEffects == null)
            return;

        for (int i = 0; i < Data.passiveEffects.Count; i++)
        {
            PassiveEffectData effect = Data.passiveEffects[i];
            if (effect == null || effect.trigger != trigger || effect.amount <= 0)
                continue;

            if (!TryActivatePassiveEffect(i, effect))
                continue;

            ApplyTriggeredPassiveEffect(effect, opponent, friendlyCards);
        }
    }

    private bool TryActivatePassiveEffect(int index, PassiveEffectData effect)
    {
        if (effect.maxActivations <= 0)
            return true;

        if (index >= passiveActivationCounts.Length ||
            passiveActivationCounts[index] >= effect.maxActivations)
            return false;

        passiveActivationCounts[index]++;
        return true;
    }

    private void ApplyTriggeredPassiveEffect(
        PassiveEffectData effect,
        CardDisplay opponent,
        List<CardDisplay> friendlyCards)
    {
        switch (effect.target)
        {
            case PassiveTarget.Self:
                ApplyPassiveAction(this, effect);
                break;

            case PassiveTarget.Opponent:
            case PassiveTarget.SameLaneOpponent:
                ApplyPassiveAction(opponent, effect);
                break;

            case PassiveTarget.FriendlyTeam:
                if (friendlyCards == null)
                    return;
                foreach (CardDisplay friendlyCard in friendlyCards)
                    ApplyPassiveAction(friendlyCard, effect);
                break;

            case PassiveTarget.LowestHealthFriendly:
            {
                CardDisplay lowestHealthAlly = FindLowestHealthAlly(
                    friendlyCards,
                    effect.action == PassiveAction.Heal);
                ApplyPassiveAction(lowestHealthAlly, effect);
                break;
            }
        }
    }

    private void ApplyPassiveAction(
        CardDisplay target,
        PassiveEffectData effect)
    {
        if (target == null)
            return;

        int amount = Mathf.Max(0, effect.amount);
        switch (effect.action)
        {
            case PassiveAction.AddAttack:
                target.CurrentAttack += amount;
                target.passiveAttackChange += amount;
                break;

            case PassiveAction.AddDefense:
                target.CurrentDefense += amount;
                target.passiveDefenseChange += amount;
                break;

            case PassiveAction.AddMaxHealth:
                target.CurrentMaxHealth += amount;
                target.CurrentHealth += amount;
                target.passiveMaxHealthChange += amount;
                break;

            case PassiveAction.AddSpeed:
                target.CurrentSpeed += amount;
                target.passiveSpeedChange += amount;
                target.ShowSpeedBuffEffect(amount);
                break;

            case PassiveAction.AddPierce:
                target.CurrentPierce += amount;
                target.passivePierceChange += amount;
                break;

            case PassiveAction.AddShield:
                target.CurrentShield += amount;
                target.passiveShieldChange += amount;
                target.ShowFloatingFeedback($"+{amount} SHIELD", target.shieldTextColor);
                break;

            case PassiveAction.ReduceShield:
                target.ReduceShield(amount);
                break;

            case PassiveAction.Heal:
            {
                int healthBeforeHeal = target.CurrentHealth;
                target.Heal(amount);
                target.passiveHealthRestored += target.CurrentHealth - healthBeforeHeal;
                break;
            }

            case PassiveAction.Stun:
                target.StunForRounds(amount + 1);
                break;

            case PassiveAction.GrantImmunity:
                target.GrantImmunityForRounds(amount);
                break;
        }

        target.RefreshStats();
    }

    private void GrantImmunityForRounds(int rounds)
    {
        if (rounds <= 0)
            return;

        ImmunityRounds = Mathf.Max(ImmunityRounds, rounds);
        immunityTriggeredThisRound = true;
        ShowFloatingFeedback("IMMUNITY", immunityTextColor);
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

    private static CardDisplay FindLowestHealthAlly(
        List<CardDisplay> friendlyCards,
        bool mustBeInjured)
    {
        if (friendlyCards == null)
            return null;

        CardDisplay lowest = null;

        foreach (CardDisplay card in friendlyCards)
        {
            if (card == null || card.Data == null || card.CurrentHealth <= 0)
                continue;

            if (mustBeInjured &&
                card.CurrentHealth >= card.CurrentMaxHealth)
                continue;

            if (lowest == null ||
                card.CurrentHealth < lowest.CurrentHealth)
            {
                lowest = card;
            }
        }

        return lowest;
    }

    private void RefreshStats()
    {
        if (attackText != null)
            attackText.text = CurrentAttack.ToString();

        if (defenseText != null)
            defenseText.text = CurrentDefense.ToString();

        if (healthText != null)
            healthText.text = CurrentHealth.ToString();

        if (shieldEffectImage != null)
            shieldEffectImage.enabled = CurrentShield > 0 && !IsImmune;

        // Shield and status overlays share CardFront with the star row. Keep
        // every star holder above those full-card overlays after each refresh.
        KeepStarHoldersInFront();

        bool stunned = IsStunned;
        bool immune = IsImmune;

        if (stunDimImage != null)
            stunDimImage.enabled = stunned;

        if (stunIconImage != null)
            stunIconImage.enabled = stunned && stunIcon != null;

        if (immunityEffectImage != null)
            immunityEffectImage.enabled = immune && immunityMaterialInstance != null;

        if (immunityIconImage != null)
            immunityIconImage.enabled = immune && immunityEyeIcon != null;

        UpdateStatusIconPositions(stunned, immune);
    }

    private void CreateShieldEffect()
    {
        if (shieldEffectMaterial == null)
            return;

        RectTransform cardRect = GetComponent<RectTransform>();
        if (cardRect == null)
            return;

        Transform effectParent = GetStatusEffectParent(cardRect);

        GameObject effectObject = new GameObject(
            "ShieldEffect",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        effectObject.layer = gameObject.layer;
        effectObject.transform.SetParent(effectParent, false);
        effectObject.transform.SetAsLastSibling();

        RectTransform effectRect = effectObject.GetComponent<RectTransform>();
        effectRect.anchorMin = Vector2.zero;
        effectRect.anchorMax = Vector2.one;
        effectRect.offsetMin = Vector2.zero;
        effectRect.offsetMax = Vector2.zero;

        shieldEffectImage = effectObject.GetComponent<Image>();
        shieldEffectImage.color = Color.white;
        shieldEffectImage.raycastTarget = false;
        shieldEffectImage.maskable = true;

        shieldMaterialInstance = new Material(shieldEffectMaterial);
        shieldMaterialInstance.SetColor("_ShieldColor", shieldEffectColor);
        shieldMaterialInstance.SetFloat("_CornerRadius", shieldCornerRadius);
        shieldMaterialInstance.SetFloat("_RimThickness", shieldRimThickness);
        shieldMaterialInstance.SetFloat("_RimOpacity", shieldRimOpacity);
        shieldMaterialInstance.SetFloat("_SurfaceOpacity", shieldSurfaceOpacity);
        shieldMaterialInstance.SetFloat("_FlowSpeed", shieldFlowSpeed);
        shieldEffectImage.material = shieldMaterialInstance;
        shieldEffectImage.enabled = false;
    }

    private void CreateStatusEffects()
    {
        RectTransform cardRect = GetComponent<RectTransform>();
        if (cardRect == null)
            return;

        Transform effectParent = GetStatusEffectParent(cardRect);

        // The immunity film sits below the stun dimmer so both statuses remain
        // legible when a card is stunned and immune at the same time.
        immunityEffectImage = CreateOverlayImage(
            "ImmunityEffect",
            effectParent,
            null,
            Color.white,
            true,
            Vector2.zero);

        if (immunityEffectMaterial != null)
        {
            immunityMaterialInstance = new Material(immunityEffectMaterial);
            immunityMaterialInstance.SetColor("_ImmuneColor", immunityEffectColor);
            immunityMaterialInstance.SetFloat("_CornerRadius", immunityCornerRadius);
            immunityMaterialInstance.SetFloat("_SurfaceOpacity", immunitySurfaceOpacity);
            immunityMaterialInstance.SetFloat("_EdgeOpacity", immunityEdgeOpacity);
            immunityMaterialInstance.SetFloat("_FlowSpeed", immunityFlowSpeed);
            immunityEffectImage.material = immunityMaterialInstance;
        }

        stunDimImage = CreateOverlayImage(
            "StunDimOverlay",
            effectParent,
            null,
            stunDimColor,
            true,
            Vector2.zero);

        stunIconImage = CreateOverlayImage(
            "StunIcon",
            effectParent,
            stunIcon,
            Color.white,
            false,
            stunIconSize);
        stunIconRect = stunIconImage.rectTransform;

        immunityIconImage = CreateOverlayImage(
            "ImmunityEyeIcon",
            effectParent,
            immunityEyeIcon,
            Color.white,
            false,
            immunityIconSize);
        immunityIconRect = immunityIconImage.rectTransform;
    }

    private Transform GetStatusEffectParent(RectTransform fallback)
    {
        CardHover cardHover = GetComponentInChildren<CardHover>(true);
        return cardHover != null ? cardHover.transform : fallback;
    }

    private Image CreateOverlayImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Color color,
        bool stretchToCard,
        Vector2 size)
    {
        GameObject overlayObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        overlayObject.layer = gameObject.layer;
        overlayObject.transform.SetParent(parent, false);
        overlayObject.transform.SetAsLastSibling();

        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        if (stretchToCard)
        {
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
        }
        else
        {
            overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
            overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
            overlayRect.anchoredPosition = Vector2.zero;
            overlayRect.sizeDelta = size;
        }

        Image overlayImage = overlayObject.GetComponent<Image>();
        overlayImage.sprite = sprite;
        overlayImage.color = color;
        overlayImage.raycastTarget = false;
        overlayImage.maskable = true;
        overlayImage.preserveAspect = !stretchToCard;
        overlayImage.enabled = false;
        return overlayImage;
    }

    private void UpdateStatusIconPositions(bool stunned, bool immune)
    {
        if (stunIconRect == null || immunityIconRect == null)
            return;

        if (stunned && immune)
        {
            stunIconRect.anchoredPosition = Vector2.up * combinedStatusIconOffset;
            immunityIconRect.anchoredPosition = Vector2.down * combinedStatusIconOffset;
        }
        else
        {
            stunIconRect.anchoredPosition = Vector2.zero;
            immunityIconRect.anchoredPosition = Vector2.zero;
        }
    }

    private static void DestroyRuntimeMaterial(Material material)
    {
        if (material == null)
            return;

        if (Application.isPlaying)
            Destroy(material);
        else
            DestroyImmediate(material);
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

    private void ShowFloatingFeedback(
        string message,
        Color color)
    {
        if (!showFloatingCombatText || string.IsNullOrWhiteSpace(message))
            return;

        RectTransform cardRect = GetComponent<RectTransform>();
        if (cardRect == null)
            return;

        Transform effectParent = GetStatusEffectParent(cardRect);
        int textSlot = 0;
        while (activeFloatingTextSlots.Contains(textSlot))
            textSlot++;
        activeFloatingTextSlots.Add(textSlot);

        GameObject textObject = new GameObject(
            "FloatingCombatText",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.layer = effectParent.gameObject.layer;
        textObject.transform.SetParent(effectParent, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(190f, 40f);
        textRect.localScale = Vector3.one * floatingTextStartScale;

        Vector2 startPosition = new Vector2(
            0f, floatingTextStartHeight + textSlot * floatingTextSlotSpacing);
        textRect.anchoredPosition = startPosition;

        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        label.font = nameText != null && nameText.font != null
            ? nameText.font
            : TMP_Settings.defaultFontAsset;
        label.text = message;
        label.color = color;
        label.fontSize = floatingTextFontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;

        textRect.SetAsLastSibling();
        StartCoroutine(AnimateFloatingFeedback(
            label, textRect, startPosition, textSlot));
    }

    private void ShowSpeedBuffEffect(int speedGain)
    {
        if (speedGain <= 0)
            return;

        ShowFloatingFeedback($"+{speedGain} SPEED", speedBuffEffectColor);

        if (!showSpeedBuffParticles)
            return;

        RectTransform cardRect = GetComponent<RectTransform>();
        if (cardRect == null)
            return;

        Transform effectParent = GetStatusEffectParent(cardRect);
        int particleCount = Mathf.Clamp(speedBuffParticleCount, 1, 8);

        for (int i = 0; i < particleCount; i++)
        {
            GameObject particleObject = new GameObject(
                "SpeedBuffArrowParticle",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(Outline));
            particleObject.layer = effectParent.gameObject.layer;
            particleObject.transform.SetParent(effectParent, false);

            RectTransform particleRect =
                particleObject.GetComponent<RectTransform>();
            particleRect.anchorMin = new Vector2(0.5f, 0.5f);
            particleRect.anchorMax = new Vector2(0.5f, 0.5f);
            particleRect.pivot = new Vector2(0.5f, 0.5f);
            particleRect.sizeDelta = new Vector2(42f, 46f);

            TextMeshProUGUI arrow =
                particleObject.GetComponent<TextMeshProUGUI>();
            arrow.font = nameText != null && nameText.font != null
                ? nameText.font
                : TMP_Settings.defaultFontAsset;
            arrow.text = "↑";
            arrow.color = speedBuffEffectColor;
            arrow.fontSize = speedBuffParticleFontSize;
            arrow.fontStyle = FontStyles.Bold;
            arrow.alignment = TextAlignmentOptions.Center;
            arrow.raycastTarget = false;

            Outline glow = particleObject.GetComponent<Outline>();
            glow.effectColor = new Color(
                speedBuffEffectColor.r,
                speedBuffEffectColor.g,
                speedBuffEffectColor.b,
                0.65f);
            glow.effectDistance = new Vector2(2f, 2f);
            glow.useGraphicAlpha = true;

            float spread = speedBuffParticleSpread * 0.5f;
            Vector2 startPosition = new Vector2(
                Random.Range(-spread, spread),
                Random.Range(-10f, 12f));
            particleRect.anchoredPosition = startPosition;
            particleRect.localScale = Vector3.one * Random.Range(0.65f, 1f);
            particleRect.SetAsLastSibling();

            StartCoroutine(AnimateSpeedBuffParticle(
                arrow,
                glow,
                particleRect,
                startPosition,
                i * 0.065f));
        }
    }

    private IEnumerator AnimateSpeedBuffParticle(
        TextMeshProUGUI arrow,
        Outline glow,
        RectTransform particleRect,
        Vector2 startPosition,
        float startDelay)
    {
        if (startDelay > 0f)
            yield return new WaitForSecondsRealtime(startDelay);

        float duration = Mathf.Max(0.15f, speedBuffParticleDuration);
        float elapsed = 0f;
        Color baseColor = speedBuffEffectColor;
        float startScale = particleRect.localScale.x;

        while (elapsed < duration && arrow != null && particleRect != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 2f);
            float alpha = 1f - Mathf.SmoothStep(0.18f, 1f, progress);

            particleRect.anchoredPosition = startPosition +
                Vector2.up * (speedBuffParticleRise * easedProgress);
            float scale = startScale * Mathf.Lerp(0.9f, 1.2f, progress);
            particleRect.localScale = Vector3.one * scale;
            arrow.color = new Color(
                baseColor.r,
                baseColor.g,
                baseColor.b,
                baseColor.a * alpha);

            if (glow != null)
            {
                Color glowColor = glow.effectColor;
                glowColor.a = 0.65f * alpha;
                glow.effectColor = glowColor;
            }

            yield return null;
        }

        if (particleRect != null)
            Destroy(particleRect.gameObject);
    }

    private IEnumerator AnimateFloatingFeedback(
        TMP_Text label,
        RectTransform textRect,
        Vector2 startPosition,
        int textSlot)
    {
        float duration = Mathf.Max(0.2f, floatingTextDuration);
        float popDuration = Mathf.Clamp(
            floatingTextPopDuration, 0.05f, duration);
        Vector2 endPosition = startPosition + Vector2.up * floatingTextRise;
        float elapsed = 0f;

        while (elapsed < duration && label != null && textRect != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 2f);

            textRect.anchoredPosition = Vector2.Lerp(
                startPosition, endPosition, easedProgress);

            float popProgress = Mathf.Clamp01(elapsed / popDuration);
            float scale;
            if (popProgress < 0.55f)
            {
                float growProgress = popProgress / 0.55f;
                float easedGrow = 1f - Mathf.Pow(1f - growProgress, 3f);
                scale = Mathf.Lerp(
                    floatingTextStartScale,
                    floatingTextOvershootScale,
                    easedGrow);
            }
            else
            {
                float settleProgress = (popProgress - 0.55f) / 0.45f;
                float easedSettle = settleProgress * settleProgress *
                    (3f - 2f * settleProgress);
                scale = Mathf.Lerp(
                    floatingTextOvershootScale, 1f, easedSettle);
            }

            textRect.localScale = Vector3.one * scale;
            label.alpha = 1f - progress;
            yield return null;
        }

        activeFloatingTextSlots.Remove(textSlot);
        if (textRect != null)
            Destroy(textRect.gameObject);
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
