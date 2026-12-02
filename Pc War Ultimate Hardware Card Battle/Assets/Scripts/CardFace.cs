
using UnityEngine;
using TMPro;

public class CardFace : MonoBehaviour
{
    public TMP_Text cardNameText;

    public void SetCardName(string cardName)
    {
        if (cardNameText != null)
            cardNameText.text = cardName;
    }
}
