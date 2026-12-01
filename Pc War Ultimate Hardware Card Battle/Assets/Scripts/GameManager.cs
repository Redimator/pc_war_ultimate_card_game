
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public CardView cardPrefab;
    public List<CardData> deck = new List<CardData>();

    public Transform playerHand;
    public Transform opponentHand;

    public BoardSlot[] playerSlots;
    public BoardSlot[] opponentSlots;

    public TMP_Text roundLabel;
    public TMP_Text statusLabel;
    public Button endTurnButton;

    int round = 1;
    bool battleStarted;
    bool gameOver;
    CardView selectedCard;

    void Start()
    {
        endTurnButton.onClick.AddListener(EndTurn);

        DrawCards(playerHand, true, 5);
        DrawCards(opponentHand, false, 5);

        EnsureHardware(playerHand, true);
        EnsureHardware(opponentHand, false);

        DeployOpponentHardware();

        UpdateUI();
        statusLabel.text = "Deploy a hardware card to begin.";
    }

    CardView CreateCard(CardData data, bool isPlayer, Transform parent)
    {
        CardView card = Instantiate(cardPrefab, parent);
        card.Setup(data, isPlayer, this);
        return card;
    }

    void DrawCards(Transform hand, bool isPlayer, int amount)
    {
        if (deck.Count == 0)
            return;

        for (int i = 0; i < amount; i++)
        {
            int index = Random.Range(0, deck.Count);
            CreateCard(deck[index], isPlayer, hand);
        }
    }

    void EnsureHardware(Transform hand, bool isPlayer)
    {
        bool hasHardware = false;

        foreach (CardView card in hand.GetComponentsInChildren<CardView>())
        {
            if (card.data.cardType == CardType.Hardware)
                hasHardware = true;
        }

        if (hasHardware)
            return;

        List<CardData> hardware = deck.FindAll(
            card => card.cardType == CardType.Hardware
        );

        if (hardware.Count == 0)
            return;

        CardView[] cards = hand.GetComponentsInChildren<CardView>();

        if (cards.Length > 0)
            Destroy(cards[cards.Length - 1].gameObject);

        CreateCard(
            hardware[Random.Range(0, hardware.Count)],
            isPlayer,
            hand
        );
    }

    public bool TryDeploy(CardView card, BoardSlot slot)
    {
        if (gameOver || card == null || slot == null)
            return false;

        if (!card.inHand ||
            card.data.cardType != CardType.Hardware ||
            card.isPlayer != slot.isPlayerSlot ||
            slot.occupant != null)
            return false;

        if (!card.isPlayer)
            return false;

        card.inHand = false;
        card.currentSlot = slot;
        slot.occupant = card;

        card.transform.SetParent(slot.transform, false);

        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        if (!battleStarted)
        {
            battleStarted = true;
            statusLabel.text = "Battle started! Select a friendly card, then an enemy.";
        }

        UpdateUI();
        return true;
    }

    void DeployOpponentHardware()
    {
        CardView[] cards = opponentHand.GetComponentsInChildren<CardView>();

        foreach (CardView card in cards)
        {
            if (card.data.cardType != CardType.Hardware)
                continue;

            foreach (BoardSlot slot in opponentSlots)
            {
                if (slot.occupant != null)
                    continue;

                card.inHand = false;
                card.currentSlot = slot;
                slot.occupant = card;
                card.transform.SetParent(slot.transform, false);

                RectTransform rect = card.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.localScale = Vector3.one;

                return;
            }
        }
    }

    public bool TryApplySupport(CardView support, CardView target)
    {
        if (gameOver || support == null || target == null)
            return false;

        if (!battleStarted || !support.inHand ||
            support.isPlayer != target.isPlayer ||
            target.data.cardType != CardType.Hardware)
            return false;

        if (support.data.cardType == CardType.Debuff)
        {
            if (target.isPlayer)
                return false;

            target.damageModifier -= support.data.supportAmount;
        }
        else
        {
            if (!target.isPlayer)
                return false;

            if (support.data.cardType == CardType.Buff)
                target.damageModifier += support.data.supportAmount;

            else if (support.data.cardType == CardType.Heal)
                target.currentHP = Mathf.Min(
                    target.data.maxHP,
                    target.currentHP + support.data.supportAmount
                );
            else
                return false;
        }

        if (target.supportIcon != null)
        {
            target.supportIcon.sprite = support.data.artwork;
            target.supportIcon.gameObject.SetActive(true);
        }

        target.RefreshStats();

        support.inHand = false;
        Destroy(support.gameObject);

        statusLabel.text = support.data.cardName +
            " applied to " + target.data.cardName + ".";

        return true;
    }

    public void HandleCardClick(CardView card)
    {
        if (gameOver || !battleStarted || card == null ||
            card.data.cardType != CardType.Hardware)
            return;

        if (card.isPlayer)
        {
            selectedCard = card;
            statusLabel.text = "Selected " + card.data.cardName +
                ". Choose an enemy card to attack.";
            return;
        }

        if (selectedCard == null || !selectedCard.isPlayer ||
            selectedCard.hasAttacked)
            return;

        Attack(selectedCard, card);
        selectedCard = null;
    }

    void Attack(CardView attacker, CardView target)
    {
        int damage = Mathf.Max(
            1,
            attacker.data.damage + attacker.damageModifier
            - target.data.defense - target.defenseModifier
        );

        target.currentHP -= damage;
        attacker.hasAttacked = true;

        statusLabel.text = attacker.data.cardName + " dealt " +
            damage + " damage to " + target.data.cardName + ".";

        target.RefreshStats();

        if (target.currentHP <= 0)
        {
            target.currentSlot.occupant = null;
            target.currentSlot = null;
            Destroy(target.gameObject);
        }

        CheckGameEnd();
        UpdateUI();
    }

    void EndTurn()
    {
        if (gameOver || !battleStarted)
        {
            statusLabel.text = "Deploy hardware before ending your turn.";
            return;
        }

        if (round >= 10)
        {
            FinishGame();
            return;
        }

        round++;

        DrawCards(playerHand, true, 2);
        DrawCards(opponentHand, false, 2);

        foreach (BoardSlot slot in playerSlots)
        {
            if (slot.occupant != null)
                slot.occupant.hasAttacked = false;
        }

        EnemyTurn();

        selectedCard = null;
        CheckGameEnd();
        UpdateUI();
    }

    void EnemyTurn()
    {
        List<CardView> enemies = new List<CardView>();
        List<CardView> targets = new List<CardView>();

        foreach (BoardSlot slot in opponentSlots)
        {
            if (slot.occupant != null &&
                !slot.occupant.hasAttacked)
                enemies.Add(slot.occupant);
        }

        foreach (BoardSlot slot in playerSlots)
        {
            if (slot.occupant != null)
                targets.Add(slot.occupant);
        }

        foreach (CardView enemy in enemies)
        {
            if (targets.Count == 0)
                break;

            CardView target = targets[Random.Range(0, targets.Count)];

            int damage = Mathf.Max(
                1,
                enemy.data.damage + enemy.damageModifier
                - target.data.defense - target.defenseModifier
            );

            target.currentHP -= damage;
            enemy.hasAttacked = true;
            target.RefreshStats();

            statusLabel.text = enemy.data.cardName +
                " dealt " + damage + " damage to " +
                target.data.cardName + ".";

            if (target.currentHP <= 0)
            {
                target.currentSlot.occupant = null;
                target.currentSlot = null;
                targets.Remove(target);
                Destroy(target.gameObject);
            }
        }
    }

    void CheckGameEnd()
    {
        bool playerHasHardware = false;
        bool opponentHasHardware = false;

        foreach (BoardSlot slot in playerSlots)
            if (slot.occupant != null)
                playerHasHardware = true;

        foreach (BoardSlot slot in opponentSlots)
            if (slot.occupant != null)
                opponentHasHardware = true;

        if (!playerHasHardware)
        {
            gameOver = true;
            statusLabel.text = "Defeat! All your hardware has been destroyed.";
        }
        else if (!opponentHasHardware)
        {
            gameOver = true;
            statusLabel.text = "Victory! All enemy hardware has been destroyed.";
        }

        if (gameOver)
            endTurnButton.interactable = false;
    }

    int RemainingHP(BoardSlot[] slots)
    {
        int total = 0;

        foreach (BoardSlot slot in slots)
            if (slot.occupant != null)
                total += Mathf.Max(0, slot.occupant.currentHP);

        return total;
    }

    void FinishGame()
    {
        gameOver = true;

        int playerHP = RemainingHP(playerSlots);
        int opponentHP = RemainingHP(opponentSlots);

        if (playerHP > opponentHP)
            statusLabel.text = "Victory! You have more remaining HP.";
        else if (opponentHP > playerHP)
            statusLabel.text = "Defeat! The opponent has more remaining HP.";
        else
            statusLabel.text = "Draw! Both sides have equal remaining HP.";

        endTurnButton.interactable = false;
    }

    void UpdateUI()
    {
        roundLabel.text = "Round " + round + " / 10";
    }
}