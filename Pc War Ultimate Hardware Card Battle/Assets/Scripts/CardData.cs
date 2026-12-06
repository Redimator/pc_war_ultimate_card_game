
using System;
using System.Collections.Generic;
using UnityEngine;

public enum CardType
{
    Component,
    Support
}

public enum CardBrand
{
    Other,
    Intel,
    AMD,
    Nvidia,
    Gigabyte
}

public enum SupportEffect
{
    None,
    Heal,
    AttackBuff,
    DefenseBuff,
    HealAndBuff,
    SpeedBuff,
    Stun,
    Shield
}

public enum PassiveTrigger
{
    WhileDeployed,
    WhenHit,
    AfterAttack
}

public enum PassiveTarget
{
    Self,
    FriendlyTeam,
    SameLaneOpponent,
    Opponent,
    LowestHealthFriendly
}

public enum PassiveAction
{
    AddAttack,
    AddDefense,
    AddMaxHealth,
    AddSpeed,
    AddPierce,
    AddShield,
    ReduceShield,
    Heal,
    Stun,
    GrantImmunity
}

[Serializable]
public class PassiveEffectData
{
    [Tooltip("WhileDeployed applies reversible stat auras. WhenHit and AfterAttack trigger once per matching event.")]
    public PassiveTrigger trigger;
    [Tooltip("Choose this card, its team, the opposing component, or its lowest-health teammate as the target.")]
    public PassiveTarget target;
    [Tooltip("WhileDeployed supports attack, defense, max health, speed, pierce, and shield changes. Use WhenHit or AfterAttack for healing, stun, and immunity.")]
    public PassiveAction action;
    [Min(0)] public int amount;
    [Tooltip("0 means unlimited. Use this to cap effects such as SSD attack stacks.")]
    [Min(0)] public int maxActivations;
}

[CreateAssetMenu(fileName = "NewCard", menuName = "Card Game/Card Data")]
public class CardData : ScriptableObject
{
    public string cardName;
    public CardType cardType;

    [Header("Brand")]
    [Tooltip("Hardware brand shown in the component's card details.")]
    public CardBrand brand = CardBrand.Other;

    public int attack;
    public int defense;
    public int health;

    [Min(0)] public int speed = 1;
    [Min(0)] public int pierce;

    [Header("Star Upgrade Gains")]
    [Tooltip("Stat gains each time two matching cards of the same star level merge. Maximum level is 5.")]
    [Min(0)] public int starAttackGain = 1;
    [Min(0)] public int starDefenseGain = 1;
    [Min(0)] public int starHealthGain = 2;
    [Min(0)] public int starSpeedGain;
    [Min(0)] public int starPierceGain;

    [Header("Component Passive")]
    [Tooltip("Custom passive title shown in the card info panel.")]
    public string passiveName;
    [Tooltip("Custom passive description shown in the card info panel. Leave blank to describe the configured rules.")]
    [TextArea] public string passiveDescription;
    [Tooltip("Add a rule for each part of this passive. Rules determine both its behavior and its default info text.")]
    public List<PassiveEffectData> passiveEffects = new List<PassiveEffectData>();
    [Tooltip("Cards with the same group share the source limit, such as 'gpu'. Leave blank for no source limit.")]
    public string passiveStackGroup;
    [Tooltip("Maximum deployed passive sources in this group. 0 means unlimited.")]
    [Min(0)] public int passiveStackLimit;

    [Header("Support Ability")]
    public SupportEffect supportEffect;
    [Min(0)] public int supportAmount = 3;
    [TextArea] public string description;
}
