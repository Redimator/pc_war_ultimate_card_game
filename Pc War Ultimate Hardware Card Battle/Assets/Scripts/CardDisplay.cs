
using UnityEngine;
using TMPro;

public class CardDisplay : MonoBehaviour
{
    public TMP_Text nameText;
    public TMP_Text attackText;
    public TMP_Text defenseText;
    public TMP_Text healthText;

    public CardData Data { get; private set; }
    public int CurrentAttack { get; private set; }
    public int CurrentDefense { get; private set; }
    public int CurrentHealth { get; private set; }
    public int CurrentSpeed { get; private set; }
    public int CurrentShield { get; private set; }
    public int StunRounds { get; private set; }
    public bool IsStunned => StunRounds > 0;

    public void SetCardData(CardData data)
    {
        if (data == null)
            return;

        Data = data;
        CurrentAttack = data.attack;
        CurrentDefense = data.defense;
        CurrentHealth = data.health;
        CurrentSpeed = data.speed;
        CurrentShield = 0;
        StunRounds = 0;

        if (nameText != null)
            nameText.text = data.cardName;

        RefreshStats();
    }

    public void TakeDamage(int amount)
    {
        amount = Mathf.Max(0, amount);
        int absorbedByShield = Mathf.Min(CurrentShield, amount);
        CurrentShield -= absorbedByShield;
        CurrentHealth = Mathf.Max(0, CurrentHealth - (amount - absorbedByShield));
        RefreshStats();
    }

    public void ApplySupport(SupportEffect effect, int amount)
    {
        amount = Mathf.Max(0, amount);

        switch (effect)
        {
            case SupportEffect.Heal:
                CurrentHealth = Mathf.Min(Data.health, CurrentHealth + amount);
                break;
            case SupportEffect.AttackBuff:
                CurrentAttack += amount;
                break;
            case SupportEffect.DefenseBuff:
                CurrentDefense += amount;
                break;
            case SupportEffect.HealAndBuff:
                CurrentHealth = Mathf.Min(Data.health, CurrentHealth + amount);
                CurrentAttack += Mathf.Max(1, amount / 2);
                break;
            case SupportEffect.SpeedBuff:
                CurrentSpeed += amount;
                break;
            case SupportEffect.Stun:
                StunRounds = Mathf.Max(StunRounds, Mathf.Max(1, amount));
                break;
            case SupportEffect.Shield:
                CurrentShield += amount;
                break;
        }

        RefreshStats();
    }

    public void EndCombatRound()
    {
        if (StunRounds > 0)
        {
            StunRounds--;
            RefreshStats();
        }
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
}
