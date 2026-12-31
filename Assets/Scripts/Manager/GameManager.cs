using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CardGame.Core;
using CardGame.Data;
using CardGame.Combat;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("CSV")]
    [SerializeField] private TextAsset cardCsv;
    [SerializeField] private TextAsset buffCsv;

    [Header("Scene References")]
    [SerializeField] private Player player;
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private RoomSystem roomSystem;
    [SerializeField] private CombatUIManager combatUIManager;
    [SerializeField] private RunFlowUI runFlowUI;
    [SerializeField] private PauseMenuUI pauseMenuUI;

    [Header("Demo Monster")]
    [SerializeField] private string startMonsterId = "4003";

    private DataBase db;
    private CombatEvents events;
    private BuffManager buffManager;
    private Coroutine battleWonRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapBattleScene()
    {
        if (SceneManager.GetActiveScene().name != GameSceneRoutes.BattleSceneName)
            return;

        if (FindObjectOfType<GameManager>() != null)
            return;

        var host = FindObjectOfType<RoomSystem>()?.gameObject
            ?? FindObjectOfType<CombatManager>()?.gameObject
            ?? new GameObject("//GameManager");

        host.AddComponent<GameManager>();
    }

    private void Awake()
    {
        player ??= FindObjectOfType<Player>();
        combatManager ??= FindObjectOfType<CombatManager>();
        roomSystem ??= FindObjectOfType<RoomSystem>();
        combatUIManager ??= FindObjectOfType<CombatUIManager>();

        if (runFlowUI == null)
            runFlowUI = gameObject.GetComponent<RunFlowUI>() ?? gameObject.AddComponent<RunFlowUI>();

        if (pauseMenuUI == null)
            pauseMenuUI = gameObject.GetComponent<PauseMenuUI>() ?? gameObject.AddComponent<PauseMenuUI>();
    }

    private void Start()
    {
        db = new DataBase();
        db.LoadAll(cardCsv, buffCsv, null);

        CardData.EnsureDefaultRegistered();
        MonsterData.EnsureDefaultRegistered();

        events = new CombatEvents();
        buffManager = new BuffManager(events, db);
        player.BindBuffManager(buffManager);
        combatManager.Init(db, events, buffManager, startMonsterId);
        combatManager.SetAutoStartBattle(false);

        var starterCards = BuildStarterCards();

        roomSystem ??= gameObject.GetComponent<RoomSystem>() ?? gameObject.AddComponent<RoomSystem>();
        roomSystem.Player = player;
        roomSystem.DB = db;
        roomSystem.combatManager = combatManager;
        roomSystem.Initialize();

        player.InitDeckFromList(starterCards);
        player.DeckSystem.SetCombatEvents(events);

        roomSystem.PrepareCurrentBattle();
        roomSystem.EnterRewardPhase();

        runFlowUI.Initialize(roomSystem, StartBattleAfterPreparation, ReturnToMainMenu);
        pauseMenuUI.Initialize(combatManager, CanPauseGameplay, ReturnToMainMenu);

        combatManager.OnBattleWon -= HandleBattleWon;
        combatManager.OnBattleLost -= HandleBattleLost;
        roomSystem.OnRunWon -= HandleRunWon;
        roomSystem.OnRunLost -= HandleRunLost;

        combatManager.OnBattleWon += HandleBattleWon;
        combatManager.OnBattleLost += HandleBattleLost;
        roomSystem.OnRunWon += HandleRunWon;
        roomSystem.OnRunLost += HandleRunLost;

        runFlowUI.ShowRewardSelection();
        combatUIManager?.ForceRefresh();
    }

    private List<CardData> BuildStarterCards()
    {
        // 使用已注册的卡牌 ID
        var poolIds = new[] { "2001", "2001", "2002", "2002", "2002", "2003", "2003", "2003", "2003", "2003", "2004"
            , "2005", "2005", "2006", "2006", "2008", "2009", "2011", "2017" };
        var starterCards = new List<CardData>();
        for (int i = 0; i < poolIds.Length; i++)
        {
            string id = poolIds[i];
            var card = CardData.Get(id);
            if (card != null)
                starterCards.Add(card);
        }
        Debug.Log($"[GameManager] 初始牌库已构建，共 {starterCards.Count} 张");
        return starterCards;
    }

    private void HandleBattleWon()
    {
        if (battleWonRoutine != null)
            StopCoroutine(battleWonRoutine);

        battleWonRoutine = StartCoroutine(HandleBattleWonRoutine());
    }

    private IEnumerator HandleBattleWonRoutine()
    {
        int wonRoom = roomSystem.currentLevel;
        bool wasFinalBattle = roomSystem.IsFinalLevel;

        combatUIManager?.ShowRoomVictoryPopup(wonRoom, 3f);
        yield return new WaitForSecondsRealtime(3f);

        roomSystem.NotifyBattleWon();
        if (!wasFinalBattle)
        {
            runFlowUI.ShowRewardSelection();
            combatUIManager?.ForceRefresh();
        }

        battleWonRoutine = null;
    }

    private void HandleBattleLost()
    {
        roomSystem.NotifyBattleLost();
    }

    private void HandleRunWon()
    {
        pauseMenuUI?.ForceClose();
        runFlowUI.ShowRunResult("冒险完成", "当前路线的所有房间已被清空。");
    }

    private void HandleRunLost()
    {
        pauseMenuUI?.ForceClose();
        runFlowUI.ShowRunResult("冒险失败", "战斗结束。返回主菜单重新开始。");
    }

    private void StartBattleAfterPreparation()
    {
        roomSystem.FinalizeCurrentBattlePreparation();
        combatManager.EnterBattle();
        combatUIManager?.ForceRefresh();
    }

    private bool CanPauseGameplay()
    {
        return runFlowUI == null || !runFlowUI.IsOverlayVisible;
    }

    private void ReturnToMainMenu()
    {
        pauseMenuUI?.ForceClose();
        runFlowUI?.HideAll();
        GameSceneRoutes.LoadMainMenu();
    }

    private void OnDestroy()
    {
        if (combatManager != null)
        {
            combatManager.OnBattleWon -= HandleBattleWon;
            combatManager.OnBattleLost -= HandleBattleLost;
        }

        if (roomSystem != null)
        {
            roomSystem.OnRunWon -= HandleRunWon;
            roomSystem.OnRunLost -= HandleRunLost;
        }
    }
}