
using UnityEngine;
using TMPro;

public class CardDisplay : MonoBehaviour
{
    public TMP_Text nameText;
    public TMP_Text attackText;
    public TMP_Text defenseText;
    public TMP_Text healthText;

    public void SetCardData(CardData data)
    {
        if (data == null)
            return;

        nameText.text = data.cardName.ToString();
        attackText.text = data.attack.ToString();
        defenseText.text = data.defense.ToString();
        healthText.text = data.health.ToString();
    }
}
