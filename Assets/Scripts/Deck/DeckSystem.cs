using System;
using System.Collections.Generic;
using UnityEngine;
using CardGame.Data;
using CardGame.Combat;

public class DeckSystem
{
    public List<CardInstance> MasterDeck { get; private set; } = new();
    public List<CardInstance> DrawPile { get; private set; } = new();
    public List<CardInstance> Hand { get; private set; } = new();
    public List<CardInstance> DiscardPile { get; private set; } = new();
    public List<CardInstance> ExhaustPile { get; private set; } = new();
    public List<CardData> SelectionPile { get; private set; } = new();

    public event Action OnPileChanged;
    public event Action OnHandChanged;

    private CombatEvents combatEvents;
    private int maxHandCount;
    private static AudioClip cachedDrawSfx;
    private static bool hasLoadedDrawSfx;

    public void SetCombatEvents(CombatEvents events) => combatEvents = events;

    public void InitMasterDeck(List<CardInstance> deck)
    {
        MasterDeck = deck;
        OnPileChanged?.Invoke();
    }

    public void StartBattle(int maxHandCount)
    {
        this.maxHandCount = maxHandCount;

        DrawPile.Clear();
        Hand.Clear();
        DiscardPile.Clear();
        ExhaustPile.Clear();

        DrawPile.AddRange(MasterDeck.ConvertAll(c => c.Clone()));
        Shuffle(DrawPile);

        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
    }

    public void DrawCards(int count)
    {
        int drawnCount = 0;
        for (int i = 0; i < count; i++)
        {
            if (Hand.Count >= maxHandCount)
                break;

            if (DrawPile.Count == 0)
                ReshuffleDiscardIntoDrawPile();

            if (DrawPile.Count == 0)
                break;

            CardInstance card = DrawPile[0];
            DrawPile.RemoveAt(0);
            Hand.Add(card);
            drawnCount++;
        }

        if (drawnCount > 0)
            CardAudioPlayer.PlayRepeated(GetDrawSfx(), drawnCount, 0.08f, 0.75f);

        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
    }

    public bool PlayCard(CardInstance card, ICombatUnit owner = null)
    {
        if (card == null || !Hand.Contains(card))
            return false;

        Hand.Remove(card);
        combatEvents?.InvokeCardPlayed(owner, card);

        if (card.BaseData != null && card.BaseData.isExhaust)
            ExhaustPile.Add(card);
        else
            DiscardPile.Add(card);

        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
        return true;
    }

    public void ExhaustCard(CardInstance card)
    {
        if (card == null || !Hand.Contains(card))
            return;

        Hand.Remove(card);
        ExhaustPile.Add(card);
        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
    }

    public void DiscardCard(CardInstance card)
    {
        if (card == null || !Hand.Contains(card))
            return;

        Hand.Remove(card);
        DiscardPile.Add(card);
        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
    }

    public void DiscardHandAtTurnEnd()
    {
        DiscardPile.AddRange(Hand);
        Hand.Clear();
        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
    }

    public void AddCardToMasterDeck(CardInstance card)
    {
        if (card == null)
            return;

        MasterDeck.Add(card);
        OnPileChanged?.Invoke();
    }

    public void AddCardToMasterDeck(CardData cardData)
    {
        if (cardData == null)
            return;

        MasterDeck.Add(new CardInstance(cardData));
        OnPileChanged?.Invoke();
    }

    public void RemoveCardFromMasterDeck(CardInstance card)
    {
        if (card == null)
            return;

        MasterDeck.Remove(card);
        DrawPile.Remove(card);
        Hand.Remove(card);
        DiscardPile.Remove(card);
        ExhaustPile.Remove(card);
        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
    }

    public bool TryEquipExternalCardToDeckCard(CardInstance targetCard, CardInstance equipCard)
    {
        if (targetCard == null || equipCard == null || targetCard == equipCard)
            return false;

        bool success = targetCard.TryEquip(equipCard);
        if (!success)
            return false;

        OnPileChanged?.Invoke();
        OnHandChanged?.Invoke();
        return true;
    }

    public void SetSelectionPile(List<CardData> cards)
    {
        SelectionPile.Clear();
        if (cards != null)
            SelectionPile.AddRange(cards);
    }

    public bool ChooseSelectionCard(CardData selectedCard)
    {
        if (selectedCard == null || !SelectionPile.Contains(selectedCard))
            return false;

        AddCardToMasterDeck(selectedCard);
        SelectionPile.Clear();
        OnPileChanged?.Invoke();
        return true;
    }

    public bool SkipSelectionCard()
    {
        if (SelectionPile.Count == 0)
            return false;

        SelectionPile.Clear();
        return true;
    }

    private void ReshuffleDiscardIntoDrawPile()
    {
        if (DiscardPile.Count == 0)
            return;

        DrawPile.AddRange(DiscardPile);
        DiscardPile.Clear();
        Shuffle(DrawPile);
    }

    private void Shuffle(List<CardInstance> cards)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            int randomIndex = UnityEngine.Random.Range(i, cards.Count);
            (cards[i], cards[randomIndex]) = (cards[randomIndex], cards[i]);
        }
    }

    private static AudioClip GetDrawSfx()
    {
        if (hasLoadedDrawSfx)
            return cachedDrawSfx;

        cachedDrawSfx = Resources.Load<AudioClip>("Audios/UI/draw_card");
        if (cachedDrawSfx == null)
            cachedDrawSfx = Resources.Load<AudioClip>("Audios/Cards/beep1");

        hasLoadedDrawSfx = true;
        return cachedDrawSfx;
    }
}
