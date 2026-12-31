using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CardGame.Data;
using CardGame.Core;
using Random = UnityEngine.Random;

public enum RewardSelectionStep
{
    Invalid,
    NextRound,
    EquipStep,
    Complete
}

public class RewardOption
{
    public CardInstance Card { get; }
    public BuffData CursedBuff { get; }

    public RewardOption(CardInstance card, BuffData cursedBuff)
    {
        Card = card;
        CursedBuff = cursedBuff;
    }
}

public class RoomSystem : MonoBehaviour
{
    [SerializeField] private bool autoAdvanceBattles = false;
    [SerializeField] private int rewardRoundsPerBattle = 3;

    public Player Player { get; set; }
    public DataBase DB { get; set; }
    public CombatManager combatManager;

    public int totalLevels = 7;
    public int currentLevel = 1;

    public List<RewardOption> CurrentOptions { get; private set; } = new List<RewardOption>();
    public IReadOnlyList<CardInstance> RewardCardsThisBattle => _rewardCardsThisBattle;
    public int RewardRoundsLeft => _rewardRoundsLeft;
    public bool HasPendingEquipStep => !_equipUsed && DB != null && DB.GetAllCards().Any();
    public bool IsFinalLevel => currentLevel >= totalLevels;

    public event Action OnRunLost;
    public event Action OnRunWon;

    private readonly Dictionary<string, BuffData> _pendingCursedBuffs =
        new Dictionary<string, BuffData>();
    private readonly List<CardInstance> _rewardCardsThisBattle = new List<CardInstance>();
    private readonly List<CardInstance> _equipSourceOptions = new List<CardInstance>();

    private int _rewardRoundsLeft = 0;
    private bool _equipUsed = false;
    private MonsterConfig monsterConfig;

    private void Awake()
    {
        monsterConfig = new MonsterConfig();
    }

    private void OnEnable()
    {
        if (autoAdvanceBattles && combatManager != null)
        {
            combatManager.OnBattleWon += HandleBattleWon;
            combatManager.OnBattleLost += HandleBattleLost;
        }
    }

    private void OnDisable()
    {
        if (autoAdvanceBattles && combatManager != null)
        {
            combatManager.OnBattleWon -= HandleBattleWon;
            combatManager.OnBattleLost -= HandleBattleLost;
        }
    }

    public void Initialize()
    {
        _pendingCursedBuffs.Clear();
        _rewardCardsThisBattle.Clear();
        _rewardRoundsLeft = 0;
        _equipUsed = false;
        currentLevel = 1;
        monsterConfig = new MonsterConfig();

        if (Player == null)
            Player = FindObjectOfType<Player>();
        if (combatManager == null)
            combatManager = FindObjectOfType<CombatManager>();

        Player?.StartNewRun();
    }

    public void PrepareCurrentBattle()
    {
        if (combatManager == null)
            combatManager = FindObjectOfType<CombatManager>();

        if (monsterConfig == null)
            monsterConfig = new MonsterConfig();

        CurrentOptions.Clear();
        _rewardRoundsLeft = 0;
        _equipUsed = false;
        _rewardCardsThisBattle.Clear();
        _equipSourceOptions.Clear();
        combatManager.monsterId = monsterConfig.GetMonsterId(currentLevel);
    }

    public void EnterRewardPhase()
    {
        _rewardRoundsLeft = rewardRoundsPerBattle;
        _equipUsed = false;
        _rewardCardsThisBattle.Clear();
        _equipSourceOptions.Clear();
        StartNextRewardRound();
    }

    public void StartNextRewardRound()
    {
        if (DB == null)
            return;

        CurrentOptions.Clear();
        if (_rewardRoundsLeft <= 0)
            return;

        var cardPool = DB.GetAllCards()
            .OrderBy(_ => Random.value)
            .Take(3)
            .ToList();
        var buffPool = DB.GetRandomCursedBuffs(3);

        for (int i = 0; i < cardPool.Count; i++)
        {
            var cardInstance = new CardInstance(cardPool[i]);
            var buff = buffPool.Count > i ? buffPool[i] : null;
            CurrentOptions.Add(new RewardOption(cardInstance, buff));
        }
    }

    public RewardSelectionStep SelectReward(int index)
    {
        if (Player == null || index < 0 || index >= CurrentOptions.Count)
            return RewardSelectionStep.Invalid;

        var chosen = CurrentOptions[index];
        Player.DeckSystem.AddCardToMasterDeck(chosen.Card);
        _rewardCardsThisBattle.Add(chosen.Card);

        if (chosen.CursedBuff != null)
            _pendingCursedBuffs[chosen.Card.InstanceId] = chosen.CursedBuff;

        CurrentOptions.Clear();
        _rewardRoundsLeft--;

        if (_rewardRoundsLeft > 0)
        {
            StartNextRewardRound();
            return RewardSelectionStep.NextRound;
        }

        return HasPendingEquipStep
            ? RewardSelectionStep.EquipStep
            : RewardSelectionStep.Complete;
    }

    public RewardSelectionStep SkipReward()
    {
        if (_rewardRoundsLeft <= 0)
            return RewardSelectionStep.Invalid;

        CurrentOptions.Clear();
        _rewardRoundsLeft--;

        if (_rewardRoundsLeft > 0)
        {
            StartNextRewardRound();
            return RewardSelectionStep.NextRound;
        }

        return HasPendingEquipStep
            ? RewardSelectionStep.EquipStep
            : RewardSelectionStep.Complete;
    }

    public bool EquipCard(CardInstance sourceCard, CardInstance targetCard)
    {
        if (_equipUsed || Player == null || sourceCard == null || targetCard == null)
            return false;

        bool sourceWasInDeck = Player.DeckSystem.MasterDeck.Contains(sourceCard);
        bool success = Player.DeckSystem.TryEquipExternalCardToDeckCard(targetCard, sourceCard);
        if (!success)
            return false;

        if (sourceWasInDeck)
            Player.DeckSystem.RemoveCardFromMasterDeck(sourceCard);

        targetCard.isUpgraded = true;
        _equipUsed = true;
        return true;
    }

    public void SkipEquip()
    {
        _equipUsed = true;
    }

    public void AdvanceToNextBattle()
    {
        currentLevel += 1;
        PrepareCurrentBattle();
    }

    public void FinalizeCurrentBattlePreparation()
    {
        if (combatManager == null)
            combatManager = FindObjectOfType<CombatManager>();

        if (monsterConfig == null)
            monsterConfig = new MonsterConfig();

        combatManager.monsterId = monsterConfig.GetMonsterId(currentLevel);
        ApplyPendingCursedBuffs();
        CurrentOptions.Clear();
        _rewardRoundsLeft = 0;
    }

    public void EnterBattle()
    {
        combatManager?.EnterBattle();
    }

    public void NotifyBattleWon()
    {
        if (IsFinalLevel)
        {
            OnRunWon?.Invoke();
            return;
        }

        currentLevel += 1;
        PrepareCurrentBattle();
        EnterRewardPhase();
    }

    public void NotifyBattleLost()
    {
        OnRunLost?.Invoke();
    }

    public IReadOnlyList<CardInstance> GetEquipSources()
    {
        EnsureEquipSourceOptions();
        return _equipSourceOptions;
    }

    public IReadOnlyList<CardInstance> GetEquipTargets(CardInstance sourceCard)
    {
        if (Player?.DeckSystem == null || sourceCard == null)
            return Array.Empty<CardInstance>();

        return Player.DeckSystem.MasterDeck
            .Where(card =>
                card != null &&
                card != sourceCard &&
                !card.isEquippedToOther &&
                card.FreeSlots > 0)
            .ToList();
    }

    private void EnsureEquipSourceOptions()
    {
        if (_equipSourceOptions.Count > 0 || DB == null)
            return;

        foreach (var card in DB.GetAllCards().OrderBy(card => card.Cost).ThenBy(card => card.Name))
        {
            if (card == null)
                continue;

            _equipSourceOptions.Add(new CardInstance(card));
        }
    }

    private void ApplyPendingCursedBuffs()
    {
        if (Player == null || _pendingCursedBuffs.Count == 0)
            return;

        foreach (var kv in _pendingCursedBuffs)
        {
            var card = Player.DeckSystem.MasterDeck.FirstOrDefault(c => c.InstanceId == kv.Key);
            if (card != null)
            {
                card.AddExtraBuff(kv.Value.Id, 1, 0, kv.Value.PrimaryValue, kv.Value.SecondaryValue);
            }
        }

        _pendingCursedBuffs.Clear();
    }

    private void HandleBattleWon()
    {
        NotifyBattleWon();
    }

    private void HandleBattleLost()
    {
        NotifyBattleLost();
    }
}

public class MonsterConfig
{
    private readonly Dictionary<int, string> levelMonsterDict = new Dictionary<int, string>
    {
        { 1, "4001" },
        { 2, "4002" },
        { 3, "4003" },
        { 4, "4004" },
        { 5, "4005" },
        { 6, "4006" },
        { 7, "4007" }
    };

    public string GetMonsterId(int currentLevel)
    {
        return levelMonsterDict.TryGetValue(currentLevel, out string monsterId)
            ? monsterId
            : "4001";
    }
}
