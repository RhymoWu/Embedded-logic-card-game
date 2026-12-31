using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CardGame.Core;
using CardGame.Data;
using CardGame.Combat;

public enum CombatPhase
{
    Idle,
    PlayerTurn,
    MonsterTurn,
    BattleWon,
    BattleLost,
    RunWon
}

public class CombatManager : MonoBehaviour
{
    [Header("Player")]
    public Player player;

    [Header("Monster")]
    [SerializeField] private MonsterInstance monsterPrefab;
    [SerializeField] private Transform monsterRoot;
    [SerializeField] private float monsterTurnDelay = 0.5f;
    public MonsterInstance monster;

    [Header("Demo Setup")]
    [SerializeField] private bool autoStartBattle = true;
    [SerializeField] private CombatUIManager combatUIManager;
    [SerializeField] private string[] defaultStarterCardIds =
    {
        "2001",
        "2001",
        "2003",
        "2003",
        "2004",
        "2005",
        "2006"
    };

    public CombatPhase Phase { get; private set; } = CombatPhase.Idle;
    public int Turn = 0;
    public int CurrentLevel = 0;
    public string monsterId = "4001";

    public event Action<CombatPhase> OnPhaseChanged;
    public event Action OnBattleChanged;
    public event Action OnBattleWon;
    public event Action OnBattleLost;
    public event Action OnNewTurn;

    private Coroutine monsterRoutine;
    private DataBase db;
    private CombatEvents events;
    private BuffManager buffManager;
    private bool isInitialized;
    private float? timeScaleBeforePause;

    public void SetAutoStartBattle(bool autoStart)
    {
        autoStartBattle = autoStart;
    }

    public void SetPaused(bool paused)
    {
        if (paused == timeScaleBeforePause.HasValue)
            return;

        if (paused)
        {
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = timeScaleBeforePause.Value;
            timeScaleBeforePause = null;
        }
    }

    private void OnDestroy()
    {
        SetPaused(false);
    }

    private void Awake()
    {
        if (player == null)
            player = FindObjectOfType<Player>();

        if (combatUIManager == null)
            combatUIManager = FindObjectOfType<CombatUIManager>();
    }

    private void Start()
    {
        StartCoroutine(BootstrapBattleRoutine());
    }

    public void Init(DataBase database, CombatEvents combatEvents, BuffManager bm, string startMonsterId)
    {
        db = database;
        events = combatEvents;
        buffManager = bm;
        monsterId = string.IsNullOrEmpty(startMonsterId) ? "4001" : startMonsterId;
        isInitialized = true;

        if (player != null)
        {
            player.BindBuffManager(buffManager);
            player.DeckSystem.SetCombatEvents(events);
        }
    }

    public void EnterBattle()
    {
        AutoInitializeIfNeeded();
        EnsurePlayerDeckReady();
        ClearMonster();

        monster = CreateMonster(monsterId);
        if (monster == null)
            return;

        player.EnterBattle(monster);
        RecoverBattleDeckIfNeeded();
        Turn = 0;

        events?.InvokeBattleStart(player);
        events?.InvokeBattleStart(monster);

        monster.DecideIntent(0);

        SetPhase(CombatPhase.Idle);
        OnBattleChanged?.Invoke();
        combatUIManager?.OnBattleStart();

        StartPlayerTurn();
    }

    public void StartPlayerTurn()
    {
        if (Phase == CombatPhase.PlayerTurn)
            return;

        Turn++;
        SetPhase(CombatPhase.PlayerTurn);

        player.StartPlayerTurn();
        RecoverOpeningHandIfNeeded();
        events?.InvokeTurnStart(player);

        if (CheckResult())
            return;

        OnBattleChanged?.Invoke();
        OnNewTurn?.Invoke();
        combatUIManager?.OnPlayerTurnStart();
        combatUIManager?.ForceRefresh();
    }

    public bool TryPlayCard(CardInstance card)
    {
        if (Phase != CombatPhase.PlayerTurn)
            return false;

        bool success = player.TryPlayCard(card);
        if (!success)
            return false;

        CheckResult();
        OnBattleChanged?.Invoke();
        combatUIManager?.ForceRefresh();
        return true;
    }

    public void EndPlayerTurn()
    {
        if (Phase != CombatPhase.PlayerTurn)
            return;

        player.EndPlayerTurn();
        events?.InvokeTurnEnd(player);

        if (CheckResult())
            return;

        if (monsterRoutine != null)
            StopCoroutine(monsterRoutine);

        monsterRoutine = StartCoroutine(MonsterTurn());
    }

    private IEnumerator MonsterTurn()
    {
        SetPhase(CombatPhase.MonsterTurn);

        if (monster == null || !monster.IsAlive)
        {
            CheckResult();
            yield break;
        }

        monster.ClearBlock();
        events?.InvokeTurnStart(monster);
        yield return new WaitForSeconds(monsterTurnDelay);

        bool shouldReturnToPlayer = ResolveMonsterTurn();
        monsterRoutine = null;
        if (shouldReturnToPlayer)
            StartPlayerTurn();
    }

    private MonsterInstance CreateMonster(string currentMonsterId)
    {
        if (string.IsNullOrEmpty(currentMonsterId))
        {
            Debug.LogError("[CombatManager] Monster id is empty.");
            return null;
        }

        Transform parent = monsterRoot != null ? monsterRoot : transform;
        MonsterInstance newMonster = monsterPrefab != null
            ? Instantiate(monsterPrefab, parent)
            : new GameObject("Monster").AddComponent<MonsterInstance>();

        newMonster.Init(currentMonsterId, buffManager, this);
        EnsureMonsterVisual(newMonster);
        return newMonster;
    }

    private bool CheckResult()
    {
        if (player.currentHp <= 0)
        {
            SetPhase(CombatPhase.BattleLost);
            OnBattleLost?.Invoke();
            player.Die();
            return true;
        }

        if (monster != null && !monster.IsAlive)
        {
            SetPhase(CombatPhase.BattleWon);
            player.WinCombat();
            ClearMonster();
            OnBattleWon?.Invoke();
            return true;
        }

        return false;
    }

    private void ClearMonster()
    {
        if (monsterRoutine != null)
        {
            StopCoroutine(monsterRoutine);
            monsterRoutine = null;
        }

        if (monster != null)
        {
            Destroy(monster.gameObject);
            monster = null;
        }
    }

    private void SetPhase(CombatPhase phase)
    {
        if (Phase == phase)
            return;

        Phase = phase;
        OnPhaseChanged?.Invoke(phase);
    }

    private void AutoInitializeIfNeeded()
    {
        if (isInitialized)
            return;

        if (player == null)
        {
            Debug.LogError("[CombatManager] Player not found.");
            return;
        }

        CardData.EnsureDefaultRegistered();
        MonsterData.EnsureDefaultRegistered();

        db = new DataBase();
        db.LoadAll(null, null, null);
        events = new CombatEvents();
        buffManager = new BuffManager(events, db);

        player.BindBuffManager(buffManager);
        player.StartNewRun();
        player.InitDeckFromList(BuildStarterDeck());
        player.DeckSystem.SetCombatEvents(events);

        if (string.IsNullOrEmpty(monsterId))
            monsterId = "4001";

        isInitialized = true;
    }

    private IEnumerator BootstrapBattleRoutine()
    {
        yield return null;
        AutoInitializeIfNeeded();
        EnsurePlayerDeckReady();

        if (autoStartBattle && Phase == CombatPhase.Idle && monster == null)
            EnterBattle();
        else
            combatUIManager?.ForceRefresh();
    }

    private List<CardData> BuildStarterDeck()
    {
        var deck = new List<CardData>();
        foreach (var cardId in defaultStarterCardIds)
        {
            var card = CardData.Get(cardId);
            if (card != null)
                deck.Add(card);
        }

        if (deck.Count == 0)
        {
            deck.Add(CardData.Get("2001"));
            deck.Add(CardData.Get("2001"));
            deck.Add(CardData.Get("2003"));
            deck.Add(CardData.Get("2003"));
        }

        deck.RemoveAll(card => card == null);
        return deck;
    }

    private void EnsurePlayerDeckReady()
    {
        if (player == null)
            return;

        if (player.DeckSystem == null)
            player.StartNewRun();

        if (player.DeckSystem.MasterDeck.Count > 0)
            return;

        var starterDeck = BuildStarterDeck();
        if (starterDeck.Count == 0)
        {
            Debug.LogWarning("[CombatManager] Starter deck is empty.");
            return;
        }

        player.InitDeckFromList(starterDeck);
        player.DeckSystem.SetCombatEvents(events);
    }

    private void RecoverBattleDeckIfNeeded()
    {
        if (player?.DeckSystem == null || player.InitRoleData == null)
            return;

        bool noCardsInBattle =
            player.DeckSystem.Hand.Count == 0 &&
            player.DeckSystem.DrawPile.Count == 0 &&
            player.DeckSystem.DiscardPile.Count == 0 &&
            player.DeckSystem.ExhaustPile.Count == 0;

        if (!noCardsInBattle || player.DeckSystem.MasterDeck.Count == 0)
            return;

        player.DeckSystem.StartBattle(player.InitRoleData.maxHandCount);
    }

    private void RecoverOpeningHandIfNeeded()
    {
        if (player?.DeckSystem == null || player.InitRoleData == null)
            return;

        bool hasAnyBattleCards =
            player.DeckSystem.Hand.Count > 0 ||
            player.DeckSystem.DrawPile.Count > 0 ||
            player.DeckSystem.DiscardPile.Count > 0 ||
            player.DeckSystem.ExhaustPile.Count > 0;

        if (hasAnyBattleCards || player.DeckSystem.MasterDeck.Count == 0)
            return;

        player.DeckSystem.StartBattle(player.InitRoleData.maxHandCount);
        player.StartPlayerTurn();
    }

    private bool ResolveMonsterTurn()
    {
        if (monster == null || !monster.IsAlive)
            return !CheckResult();

        try
        {
            monster.TakeTurn(Mathf.Max(0, Turn - 1));
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            events?.InvokeTurnEnd(monster);
        }

        if (CheckResult())
            return false;

        try
        {
            if (monster.IsAlive)
                monster.DecideIntent(Turn);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }

        OnBattleChanged?.Invoke();
        combatUIManager?.ForceRefresh();
        return true;
    }

    private void EnsureMonsterVisual(MonsterInstance newMonster)
    {
        var renderer = newMonster.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = newMonster.gameObject.AddComponent<SpriteRenderer>();

        if (renderer.sprite != null)
            return;

        var texture = Texture2D.whiteTexture;
        renderer.sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f));
        renderer.color = new Color(0.85f, 0.35f, 0.35f, 1f);
    }
}
