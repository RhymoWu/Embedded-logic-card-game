using System;
using System.Collections.Generic;
using UnityEngine;

public class MonsterData
{
    private const string MonsterSpriteResourceRoot = "Sprites/Monsters";

    public string Id;
    public string Name;
    public bool isBoss;
    public int MaxHp;
    public string Description;
    public Sprite Sprite;

    public List<SkillStep> SkillChain = new List<SkillStep>();

    private static readonly Dictionary<string, MonsterData> registry =
        new Dictionary<string, MonsterData>();

    private static bool hasRegisteredDefaults = false;

    public MonsterData(string id, string name, int maxHp, bool isBoss = false, string description = "")
    {
        Id = id;
        Name = name;
        MaxHp = maxHp;
        this.isBoss = isBoss;
        Description = description;
    }

    public enum SkillTargetType
    {
        Self,
        Player
    }

    [Serializable]
    public struct SkillStep
    {
        public string BuffId;
        public int Stacks;
        public int Turns;
        public int PrimaryValue;
        public int SecondaryValue;
        public string IntentDescription;
        public SkillTargetType Target;

        public SkillStep(
            string buffId,
            int stacks = 1,
            int turns = 0,
            int primaryValue = 1,
            int secondaryValue = 1,
            SkillTargetType target = SkillTargetType.Player,
            string intentDescription = "")
        {
            BuffId = buffId;
            Stacks = stacks;
            Turns = turns;
            PrimaryValue = primaryValue;
            SecondaryValue = secondaryValue;
            Target = target;
            IntentDescription = intentDescription;
        }
    }

    public void AddSkill(
        string buffId,
        int stacks = 1,
        int turns = 0,
        int arg1 = 1,
        int arg2 = 1,
        SkillTargetType target = SkillTargetType.Player,
        string intentDescription = "")
    {
        SkillChain.Add(new SkillStep(buffId, stacks, turns, arg1, arg2, target, intentDescription));
    }

    public MonsterData Attack(int damage, int times)
    {
        AddSkill("1001", 1, 0, damage, times, SkillTargetType.Player, $"Attack {damage} x{times}");
        return this;
    }

    public MonsterData Defend(int block, int times)
    {
        AddSkill("1002", 1, 0, block, times, SkillTargetType.Self, $"Block {block} x{times}");
        return this;
    }

    public MonsterData Strengthen(int stacks, int turns)
    {
        AddSkill("1103", stacks, turns, 1, 1, SkillTargetType.Self, $"Strengthen {stacks}");
        return this;
    }

    public MonsterData Solid(int stacks, int turns)
    {
        AddSkill("1104", stacks, turns, 1, 1, SkillTargetType.Self, $"Solid {stacks}");
        return this;
    }

    public MonsterData Burn(int stacks, int turns)
    {
        AddSkill("1101", stacks, turns, 1, 1, SkillTargetType.Player, $"Burn {stacks}");
        return this;
    }

    public MonsterData Mark(int stacks, int turns)
    {
        AddSkill("1102", stacks, turns, 1, 1, SkillTargetType.Player, $"Mark {stacks}");
        return this;
    }

    public SkillStep GetSkill(int actionIndex)
    {
        if (SkillChain == null || SkillChain.Count == 0)
            return new SkillStep("", 0, 0, 0, 0, SkillTargetType.Self, "Idle");

        int index = Mathf.Abs(actionIndex) % SkillChain.Count;
        return SkillChain[index];
    }

    public override string ToString()
    {
        return $"[{Id}] {Name} hp:{MaxHp} boss:{isBoss} skills:{SkillChain.Count}";
    }

    public static void Register(MonsterData data)
    {
        if (data == null || string.IsNullOrEmpty(data.Id) || data.SkillChain.Count == 0)
            return;

        registry[data.Id] = data;
    }

    public static bool TryGet(string id, out MonsterData data)
    {
        EnsureDefaultRegistered();
        return registry.TryGetValue(id, out data);
    }

    public static MonsterData Get(string id)
    {
        EnsureDefaultRegistered();
        return registry.TryGetValue(id, out var data) ? data : null;
    }

    public static void ClearRegistry()
    {
        registry.Clear();
        hasRegisteredDefaults = false;
    }

    public static void EnsureDefaultRegistered()
    {
        if (hasRegisteredDefaults)
            return;

        RegisterDefaults();
        LoadRegisteredSprites();
        hasRegisteredDefaults = true;
    }

    private static void LoadRegisteredSprites()
    {
        foreach (var pair in registry)
        {
            if (pair.Value == null || pair.Value.Sprite != null)
                continue;

            pair.Value.Sprite = Resources.Load<Sprite>($"{MonsterSpriteResourceRoot}/{pair.Key}");
        }
    }

    public static void RegisterDefaults()
    {
        registry.Clear();

        Register(new MonsterData("4001", "Goblin", 100)
            .Attack(4, 1)
            .Defend(7, 1)
            .Attack(4, 1)
            .Strengthen(1, 99));

        Register(new MonsterData("4002", "Guard", 120)
            .Defend(4, 1)
            .Defend(4, 1)
            .Attack(13, 1)
            .Attack(3, 1));

        Register(new MonsterData("4003", "Triple Fang", 250)
            .Attack(4, 1)
            .Attack(4, 1)
            .Attack(9, 1));

        Register(new MonsterData("4004", "Brute", 70)
            .Strengthen(6, 99)
            .Strengthen(2, 99)
            .Strengthen(2, 99)
            .Attack(1, 1));

        Register(new MonsterData("4005", "Great Shield", 100)
            .Defend(50, 1)
            .Defend(3, 1)
            .Defend(50, 1)
            .Attack(15, 1));

        Register(new MonsterData("4006", "Raider", 70)
            .Attack(10, 1)
            .Attack(13, 1)
            .Defend(13, 1));

        Register(new MonsterData("4007", "Elite", 200)
            .Attack(8, 1)
            .Defend(14, 1)
            .Attack(8, 1)
            .Strengthen(2, 99));

        Register(new MonsterData("4008", "Burn Spirit", 140)
            .Burn(3, 99)
            .Attack(6, 1)
            .Defend(8, 1)
            .Burn(5, 99));
    }
}
