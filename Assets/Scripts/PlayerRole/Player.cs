using System.Collections.Generic;
using UnityEngine;
using CardGame.Core;
using CardGame.Data;
using CardGame.Combat;

public class Player : MonoBehaviour, ICombatUnit
{
    [SerializeField] private InitRoleData initRoleData;

    public InitRoleData InitRoleData => initRoleData;
    public Sprite RoleSprite => InitRoleData != null ? InitRoleData.roleSprite : null;
    public DeckSystem DeckSystem { get; private set; } = new();

    public string playerId { get; private set; }
    public string playerName { get; private set; }
    public int currentHp { get; private set; }
    public int currentMp { get; private set; }
    public int maxHp { get; private set; }
    public int maxMp { get; private set; }
    public int currentBlock { get; private set; }
    public bool isAlive { get; private set; }

    public string UnitId => playerId;
    public MonsterInstance currentEnemy { get; set; }
    public string UnitName => playerName;
    public int CurrentHp => currentHp;
    public int MaxHp => maxHp;
    public int MaxMp => maxMp;
    public int CurrentBlock => currentBlock;
    public bool IsAlive => isAlive;
    public List<BuffInstance> Buffs { get; private set; } = new();

    private BuffManager buffManager;
    private SpriteRenderer cachedSpriteRenderer;

    private void Awake()
    {
        cachedSpriteRenderer = GetComponent<SpriteRenderer>();

        if (InitRoleData != null)
        {
            playerId = InitRoleData.roleId;
            playerName = InitRoleData.roleName;
            maxHp = InitRoleData.initialMaxHp;
            maxMp = InitRoleData.initialMaxMp;
            currentHp = maxHp;
            currentMp = maxMp;
        }

        isAlive = true;
        ApplyRoleSprite();
    }

    private void OnValidate()
    {
        cachedSpriteRenderer = GetComponent<SpriteRenderer>();
        ApplyRoleSprite();
    }

    public void StartNewRun()
    {
        DeckSystem = new DeckSystem();
        maxHp = InitRoleData.initialMaxHp;
        currentHp = InitRoleData.initialMaxHp;
        maxMp = InitRoleData.initialMaxMp;
        currentMp = InitRoleData.initialMaxMp;
        currentBlock = 0;
        isAlive = true;
        currentEnemy = null;
        Buffs.Clear();
    }

    public void EnterBattle(MonsterInstance monster)
    {
        DeckSystem.StartBattle(InitRoleData.maxHandCount);
        maxHp = InitRoleData.initialMaxHp;
        currentHp = InitRoleData.initialMaxHp;
        maxMp = InitRoleData.initialMaxMp;
        currentMp = InitRoleData.initialMaxMp;
        currentBlock = 0;
        currentEnemy = monster;
        Buffs.Clear();
    }

    public void EnterBattle()
    {
        DeckSystem.StartBattle(InitRoleData.maxHandCount);
        maxHp = InitRoleData.initialMaxHp;
        currentHp = InitRoleData.initialMaxHp;
        maxMp = InitRoleData.initialMaxMp;
        currentMp = InitRoleData.initialMaxMp;
        currentBlock = 0;
        Buffs.Clear();
    }

    public void StartPlayerTurn()
    {
        currentMp = maxMp;
        currentBlock = 0;

        int drawCount = InitRoleData != null ? Mathf.Max(0, InitRoleData.drawPerTurn) : 0;
        DeckSystem.DrawCards(drawCount);
    }

    public void EndPlayerTurn()
    {
        DeckSystem.DiscardHandAtTurnEnd();
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || !isAlive)
            return;

        int blocked = Mathf.Min(CurrentBlock, damage);
        currentBlock -= blocked;
        int realDamage = damage - blocked;
        currentHp -= realDamage;
        currentHp = Mathf.Max(CurrentHp, 0);
    }

    public void ModifyMp(int delta) => currentMp = Mathf.Max(0, currentMp + delta);

    public void Heal(int amount)
    {
        if (amount <= 0 || !IsAlive)
            return;

        currentHp = Mathf.Min(currentHp + amount, MaxHp);
    }

    public void GainBlock(int amount)
    {
        if (amount <= 0 || !IsAlive)
            return;

        currentBlock += amount;
    }

    public bool CanPlayCard(CardInstance card)
    {
        if (card == null || !DeckSystem.Hand.Contains(card))
            return false;

        return currentMp >= card.CurrentCost;
    }

    public bool PlayCard(CardInstance card)
    {
        if (card == null || !CanPlayCard(card))
            return false;

        currentMp -= card.CurrentCost;

        foreach (var step in card.GetAllBuffSteps())
        {
            ICombatUnit targetUnit = null;
            if (step.AttachTarget == CardBuffAttachTarget.Caster)
                targetUnit = this;
            else if (step.AttachTarget == CardBuffAttachTarget.Enemy)
                targetUnit = currentEnemy;

            if (targetUnit == null || buffManager == null)
                continue;

            buffManager.AddBuff(
                targetUnit,
                step.BuffId,
                step.Stacks,
                step.Turns,
                step.PrimaryValue,
                step.SecondaryValue,
                removeAfterPlay: step.RemoveAfterPlay,
                immediateExecute: step.RemoveAfterPlay,
                sourceUnit: this);
        }

        bool success = DeckSystem.PlayCard(card, this);
        if (!success)
        {
            currentMp += card.CurrentCost;
            return false;
        }

        CardAudioPlayer.Play(card.BaseData?.PlaySfx);
        return true;
    }

    public bool TryPlayCard(CardInstance card) => PlayCard(card);

    public void AddBuff(BuffInstance buff) => Buffs.Add(buff);
    public void RemoveBuff(BuffInstance buff) => Buffs.Remove(buff);

    public void ApplyBuff(ICombatUnit target, string buffId, int stacks = 1, int turns = 0)
    {
        buffManager?.AddBuff(target, buffId, stacks, turns);
    }

    public void ApplyBuff(ICombatUnit target, string buffId, int stacks = 1, int turns = 0,
        int arg1 = 1, int arg2 = 1)
    {
        buffManager?.AddBuff(target, buffId, stacks, turns, arg1, arg2);
    }

    public void WinCombat() => currentEnemy = null;
    public void Die() => isAlive = false;

    public void BindBuffManager(BuffManager manager) => buffManager = manager;

    public void InitDeckFromList(List<CardData> cards)
    {
        DeckSystem = new DeckSystem();
        foreach (var card in cards)
            DeckSystem.AddCardToMasterDeck(card);
    }

    private void ApplyRoleSprite()
    {
        if (cachedSpriteRenderer == null || RoleSprite == null)
            return;

        cachedSpriteRenderer.sprite = RoleSprite;
        cachedSpriteRenderer.color = Color.white;
    }
}

public class CardAudioPlayer : MonoBehaviour
{
    private static CardAudioPlayer instance;
    private static Coroutine repeatedPlayRoutine;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float defaultVolume = 1f;

    public static void Play(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null)
            return;

        var player = GetOrCreateInstance();
        if (player?.audioSource == null)
            return;

        player.audioSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * player.defaultVolume);
    }

    public static void PlayRepeated(AudioClip clip, int repeatCount, float intervalSeconds = 0.08f, float volumeScale = 1f)
    {
        if (clip == null || repeatCount <= 0)
            return;

        var player = GetOrCreateInstance();
        if (player?.audioSource == null)
            return;

        if (repeatedPlayRoutine != null)
            player.StopCoroutine(repeatedPlayRoutine);

        repeatedPlayRoutine = player.StartCoroutine(
            player.PlayRepeatedRoutine(
                clip,
                repeatCount,
                Mathf.Max(0.01f, intervalSeconds),
                Mathf.Clamp01(volumeScale)));
    }

    private static CardAudioPlayer GetOrCreateInstance()
    {
        if (instance != null)
            return instance;

        instance = FindObjectOfType<CardAudioPlayer>();
        if (instance != null)
        {
            instance.EnsureAudioSource();
            return instance;
        }

        var go = new GameObject(nameof(CardAudioPlayer));
        instance = go.AddComponent<CardAudioPlayer>();
        instance.EnsureAudioSource();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        EnsureAudioSource();
    }

    private void EnsureAudioSource()
    {
        audioSource ??= GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    private System.Collections.IEnumerator PlayRepeatedRoutine(
        AudioClip clip,
        int repeatCount,
        float intervalSeconds,
        float volumeScale)
    {
        for (int i = 0; i < repeatCount; i++)
        {
            if (audioSource == null || clip == null)
                break;

            audioSource.PlayOneShot(clip, volumeScale * defaultVolume);
            if (i < repeatCount - 1)
                yield return new WaitForSeconds(intervalSeconds);
        }

        repeatedPlayRoutine = null;
    }
}
