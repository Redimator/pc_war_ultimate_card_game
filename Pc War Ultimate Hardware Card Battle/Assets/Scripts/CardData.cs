
using UnityEngine;

public enum CardType
{
    Component,
    Support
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

public enum ComponentPassive
{
    None,
    RamFirewall,
    CpuTurbo,
    GpuOverdrive,
    CpuPierce,
    GpuTeamBoost,
    PsuPower,
    RamSpeed,
    NetworkCard,
    Hdd,
    Ssd
}

[CreateAssetMenu(fileName = "NewCard", menuName = "Card Game/Card Data")]
public class CardData : ScriptableObject
{
    public string cardName;
    public CardType cardType;

    public int attack;
    public int defense;
    public int health;

    [Min(0)] public int speed = 1;
    [Min(0)] public int pierce;

    [Header("Component Passive")]
    public ComponentPassive componentPassive;
    [TextArea] public string passiveDescription;

    [Header("Support Ability")]
    public SupportEffect supportEffect;
    [Min(0)] public int supportAmount = 3;
    [TextArea] public string description;
}
