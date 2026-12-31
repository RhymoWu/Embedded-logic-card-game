using System.Collections.Generic;
using UnityEngine;
using CardGame.Core;
using CardGame.Data;
using CardGame.Combat;

public class MonsterInstance : MonoBehaviour, ICombatUnit
{
    private const string MonsterAttackSfxPath = "Audios/Monsters/attack";
    private const string MonsterDefendSfxPath = "Audios/Monsters/defend";
    private const string MonsterStrengthenSfxPath = "Audios/Monsters/strengthen";

    [Header("Damage VFX")]
    [SerializeField] private ParticleSystem bleedHitEffectPrefab;
    [SerializeField] private Transform bleedEffectAnchor;
    [SerializeField] private Vector3 bleedEffectOffset = new Vector3(0f, 0.4f, 0f);
    [SerializeField] private int bleedSortingOrderOffset = 1;
    [SerializeField] private bool useRainbowBleed;
    [SerializeField] private Gradient rainbowBleedGradient;

    [Header("Damage Motion")]
    [SerializeField] private BackgroundFloat damageTwitchFloat;

    public MonsterData BaseData { get; private set; }
    public string InstanceId { get; private set; }
    public string unitName { get; private set; }
    public int currentHp { get; private set; }
    public int maxHp { get; private set; }
    public int maxMp { get; private set; }
    public int currentBlock { get; private set; }
    public bool isAlive { get; private set; }
    public int ActionIndex { get; private set; }
    public string CurrentIntentText { get; private set; } = "";

    public string UnitId => InstanceId;
    public string UnitName => unitName;
    public int CurrentHp => currentHp;
    public int MaxHp => maxHp;
    public int MaxMp => maxMp;
    public int CurrentBlock => currentBlock;
    public bool IsAlive => isAlive;
    public List<BuffInstance> Buffs { get; private set; } = new();

    private static int _counter = 0;
    public BuffManager buffManager;
    public CombatManager combatManager;
    private bool _eventsBound;
    private SpriteRenderer cachedSpriteRenderer;
    private static readonly Dictionary<string, AudioClip> skillSfxCache = new();

    public void Init(string monsterId, BuffManager bm, CombatManager cm)
    {
        UnbindCombatEvents();
        CacheDamageMotion();
        CacheRenderers();

        BaseData = MonsterData.Get(monsterId);
        InstanceId = $"{BaseData.Id}_mi_{++_counter}";
        unitName = BaseData.Name;
        maxHp = BaseData.MaxHp;
        maxMp = 0;
        currentHp = maxHp;
        currentBlock = 0;
        isAlive = true;
        ActionIndex = 0;
        CurrentIntentText = "";
        Buffs = new List<BuffInstance>();

        buffManager = bm;
        combatManager = cm;
        BindCombatEvents();
    }

    private void OnEnable()
    {
        CacheDamageMotion();
        CacheRenderers();
        BindCombatEvents();
    }

    private void OnDisable()
    {
        UnbindCombatEvents();
    }

    public void ResetForBattle()
    {
        currentHp = BaseData.MaxHp;
        currentBlock = 0;
        ActionIndex = 0;
        Buffs.Clear();
    }

    public MonsterData.SkillStep GetCurrentSkill(int turn)
    {
        return BaseData.GetSkill(turn);
    }

    public void DecideIntent(int turn)
    {
        var skill = GetCurrentSkill(turn);
        CurrentIntentText = string.IsNullOrEmpty(skill.IntentDescription)
            ? "Intent: Unknown"
            : skill.IntentDescription;
        Debug.Log($"[{BaseData.Name}] intent: {CurrentIntentText}");
    }

    public void TakeTurn(int turn)
    {
        if (!IsAlive)
            return;

        ExecuteSkill(GetCurrentSkill(turn));
    }

    private void ExecuteSkill(MonsterData.SkillStep skill)
    {
        if (buffManager == null)
        {
            Debug.LogWarning($"[{BaseData.Name}] BuffManager is missing.");
            return;
        }

        ICombatUnit attachmentTarget = skill.Target == MonsterData.SkillTargetType.Player
            ? combatManager?.player
            : this;

        if (attachmentTarget == null)
            return;

        buffManager.AddBuff(
            attachmentTarget,
            skill.BuffId,
            skill.Stacks,
            skill.Turns,
            skill.PrimaryValue,
            skill.SecondaryValue,
            immediateExecute: true,
            sourceUnit: this);

        CardAudioPlayer.Play(GetSkillSfx(skill), 0.85f);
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

        if (realDamage > 0)
        {
            damageTwitchFloat?.TriggerHitTwitch();
            PlayBleedHitEffect();
        }

        Debug.Log($"[{BaseData.Name}] took {realDamage} damage, hp {CurrentHp}/{MaxHp}");

        if (currentHp <= 0)
            Die();
    }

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

    public void ClearBlock()
    {
        currentBlock = 0;
    }

    public void ModifyMp(int amount) { }

    public int GetBuffStacks(string buffId)
    {
        var buff = Buffs.Find(b => b.BaseData.Id == buffId);
        return buff != null ? buff.StackCount : 0;
    }

    public MonsterInstance Clone()
    {
        return null;
    }

    public override string ToString()
    {
        return $"[{InstanceId}] {BaseData.Name} hp:{CurrentHp}/{MaxHp} block:{CurrentBlock}";
    }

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

    public void Die()
    {
        isAlive = false;
        Debug.Log($"[{BaseData.Name}] died");
    }

    private void BindCombatEvents()
    {
        if (_eventsBound || combatManager == null)
            return;

        combatManager.OnBattleWon += HandleBattleWon;
        combatManager.OnBattleLost += HandleBattleLost;
        _eventsBound = true;
    }

    private void UnbindCombatEvents()
    {
        if (!_eventsBound || combatManager == null)
            return;

        combatManager.OnBattleWon -= HandleBattleWon;
        combatManager.OnBattleLost -= HandleBattleLost;
        _eventsBound = false;
    }

    private void HandleBattleWon() { }
    private void HandleBattleLost() { }

    private void CacheDamageMotion()
    {
        damageTwitchFloat ??= GetComponent<BackgroundFloat>();
        if (damageTwitchFloat == null)
            damageTwitchFloat = GetComponentInChildren<BackgroundFloat>();
    }

    private void CacheRenderers()
    {
        cachedSpriteRenderer ??= GetComponent<SpriteRenderer>();
        if (cachedSpriteRenderer == null)
            cachedSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void PlayBleedHitEffect()
    {
        if (bleedHitEffectPrefab == null)
            return;

        var anchor = bleedEffectAnchor != null ? bleedEffectAnchor : transform;
        var instance = Instantiate(
            bleedHitEffectPrefab,
            anchor.position + bleedEffectOffset,
            anchor.rotation);

        ApplyBleedSorting(instance);
        ApplyBleedColors(instance);
        instance.Play();
        Destroy(instance.gameObject, GetParticleLifetime(instance));
    }

    private void ApplyBleedSorting(ParticleSystem instance)
    {
        if (instance == null || cachedSpriteRenderer == null)
            return;

        var renderers = instance.GetComponentsInChildren<ParticleSystemRenderer>(true);
        foreach (var renderer in renderers)
        {
            renderer.sortingLayerID = cachedSpriteRenderer.sortingLayerID;
            renderer.sortingOrder = cachedSpriteRenderer.sortingOrder + bleedSortingOrderOffset;
        }
    }

    private void ApplyBleedColors(ParticleSystem instance)
    {
        if (instance == null || !useRainbowBleed)
            return;

        var gradient = HasGradientKeys(rainbowBleedGradient)
            ? rainbowBleedGradient
            : CreateDefaultRainbowGradient();

        var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var system in systems)
        {
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
        }
    }

    private static float GetParticleLifetime(ParticleSystem particle)
    {
        if (particle == null)
            return 0f;

        float longestLifetime = 0f;
        var systems = particle.GetComponentsInChildren<ParticleSystem>();
        foreach (var system in systems)
        {
            var main = system.main;
            float lifetime = main.duration;
            if (main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants)
                lifetime += main.startLifetime.constantMax;
            else
                lifetime += main.startLifetime.constant;

            if (lifetime > longestLifetime)
                longestLifetime = lifetime;
        }

        return Mathf.Max(1f, longestLifetime + 0.2f);
    }

    private static bool HasGradientKeys(Gradient gradient)
    {
        return gradient != null
            && gradient.colorKeys != null
            && gradient.colorKeys.Length > 0;
    }

    private static Gradient CreateDefaultRainbowGradient()
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.red, 0f),
                new GradientColorKey(new Color(1f, 0.5f, 0f), 0.16f),
                new GradientColorKey(Color.yellow, 0.33f),
                new GradientColorKey(Color.green, 0.5f),
                new GradientColorKey(Color.cyan, 0.66f),
                new GradientColorKey(Color.blue, 0.83f),
                new GradientColorKey(new Color(0.8f, 0f, 1f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.7f),
                new GradientAlphaKey(0f, 1f),
            });
        return gradient;
    }

    private static AudioClip GetSkillSfx(MonsterData.SkillStep skill)
    {
        if (string.IsNullOrEmpty(skill.BuffId))
            return null;

        if (skillSfxCache.TryGetValue(skill.BuffId, out var cached))
            return cached;

        string primaryPath = skill.BuffId switch
        {
            "1001" => MonsterAttackSfxPath,
            "1002" => MonsterDefendSfxPath,
            "1103" => MonsterStrengthenSfxPath,
            _ => null,
        };

        AudioClip clip = null;
        if (!string.IsNullOrEmpty(primaryPath))
            clip = Resources.Load<AudioClip>(primaryPath);

        clip ??= skill.BuffId switch
        {
            "1001" => Resources.Load<AudioClip>("Audios/Cards/hit_effect1"),
            "1002" => Resources.Load<AudioClip>("Audios/Cards/defense_effect1"),
            "1103" => Resources.Load<AudioClip>("Audios/Cards/beep1"),
            _ => null,
        };

        skillSfxCache[skill.BuffId] = clip;
        return clip;
    }
}
