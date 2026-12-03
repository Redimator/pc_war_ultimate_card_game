
using UnityEngine;

public enum CardType
{
    Component,
    Support
}

[CreateAssetMenu(fileName = "NewCard", menuName = "Card Game/Card Data")]
public class CardData : ScriptableObject
{
    public string cardName;
    public CardType cardType;

    public int attack;
    public int defense;
    public int health;
}
