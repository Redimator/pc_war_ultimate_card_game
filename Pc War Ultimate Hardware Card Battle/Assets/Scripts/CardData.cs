 using UnityEngine;

public enum CardType
{
    Hardware,
    Buff,
    Debuff,
    Heal
}

[CreateAssetMenu(fileName = "NewCard", menuName = "TCG/Card")]
public class CardData : ScriptableObject
{
    public string cardName;
    public CardType cardType;
    public Sprite artwork;
    [TextArea] public string description;

    public int maxHP = 10;
    public int damage = 3;
    public int defense = 1;

    public int supportAmount = 2;
}
