using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGame.Data
{
    /// <summary>
    /// 卡牌Buff挂载目标。
    /// 
    /// 注意：
    /// 这里不是“Buff最终作用目标”。
    /// Buff最终作用目标由 BuffData.Target 决定。
    /// 
    /// 这里表示：
    /// 打出卡牌时，这个 BuffInstance 应该挂到谁身上。
    /// </summary>
    public enum CardBuffAttachTarget
    {
        Caster,         // 挂到出牌者身上，一般是玩家
        Enemy,          // 挂到当前选择的敌人身上
        CardInstance,   // 挂到当前选择的其它卡牌身上
        Self,           // 挂到自己这张卡牌身上
    }

    /// <summary>
    /// 卡牌数据：
    /// 1. 保存某种卡牌的静态属性；
    /// 2. 保存该卡牌被打出时的 BuffChain；
    /// 3. 保存该卡牌作为装备时提供给宿主卡的 EQBuffChain；
    /// 3. 负责注册、查询、创建卡牌实例。
    /// 
    /// 注意：
    /// CardData 不直接造成伤害；
    /// CardData 只告诉 Player：
    /// “打出这张牌时，要通过 BuffManager.AddBuff 添加哪些 Buff。”
    /// </summary>
    public class CardData
    {
        private const string CardSpriteResourceRoot = "Sprites/Cards";
        private const string CardSfxResourceRoot = "Audios/Cards";
        public string Id;                  // 卡牌编号
        public string Name;                // 卡牌名称
        public int Cost;                   // 卡牌费用
        public string Description;         // 原效果描述
        public bool isExhaust;             // 是否消耗
        public string EquipDescription;    // 词条效果描述

        /// <summary>
        /// 卡牌Buff链。
        /// 
        /// 每一步最终都会被 Player 转换为：
        /// buffManager.AddBuff(unit, buffId, stacks, turns);
        /// </summary>
        public List<CardBuffStep> BuffChain = new List<CardBuffStep>();
        public List<CardBuffStep> EQBuffChain = new List<CardBuffStep>();

        private static readonly Dictionary<string, CardData> registry =
            new Dictionary<string, CardData>();

        private static bool hasRegisteredDefaults = false;

        public CardData(
            string id,
            string name,
            int cost,
            string description = "",
            bool isExhaust = false,
            string equipDescription = "")
        {
            Id = id;
            Name = name;
            Cost = cost;
            Description = description;
            this.isExhaust = isExhaust;
            EquipDescription = equipDescription;
        }

        /// <summary>
        /// 卡牌Buff链中的一步。
        /// 
        /// BuffId:
        ///     对应 BuffData.Id。
        /// 
        /// Stacks:
        ///     传入 BuffManager.AddBuff 的 stacks。
        ///     你的 BuffManager 中实际数值通常是：
        ///     BuffData.PrimaryValue * BuffInstance.StackCount。
        /// 
        /// Turns:
        ///     传入 BuffManager.AddBuff 的 turns。
        /// 
        /// AttachTarget:
        ///     这个 BuffInstance 挂到谁身上。
        ///     注意，不是最终作用目标。
        /// 
        /// RemoveAfterPlay:
        ///     是否在本次出牌结算后移除。
        ///     适合攻击、防御、治疗这类“卡牌即时效果”。
        /// 
        /// Description:
        ///     调试或显示用。
        /// </summary>
        [Serializable]
        public struct CardBuffStep
        {
            public string BuffId;
            public int Stacks;
            public int Turns;
            public int PrimaryValue;
            public int SecondaryValue;
            public CardBuffAttachTarget AttachTarget;
            public bool RemoveAfterPlay;
            public string Description;

            public CardBuffStep(
                    string buffId,
                    int stacks = 1,
                    int turns = 0,
                    int arg1 = 1,
                    int arg2 = 1,
                    CardBuffAttachTarget attachTarget = CardBuffAttachTarget.Caster,
                    bool removeAfterPlay = false,
                    string description = "")
            {
                BuffId = buffId;
                Stacks = stacks;
                Turns = turns;
                PrimaryValue = arg1;
                SecondaryValue = arg2;
                AttachTarget = attachTarget;
                RemoveAfterPlay = removeAfterPlay;
                Description = description;
            }

            public override string ToString()
            {
                return $"buff:{BuffId} stacks:{Stacks} turns:{Turns} " +
                    $"attach:{AttachTarget} removeAfterPlay:{RemoveAfterPlay} " +
                    $"primary:{PrimaryValue} secondary:{SecondaryValue}";
            }
        }

        /// <summary>
        /// 添加一个卡牌Buff步骤。
        /// </summary>
        public CardData AddBuffStep(
            string buffId,
            bool isEQ = false,
            int stacks = 1,
            int turns = 0,
            int arg1 = 1,
            int arg2 = 1,
            CardBuffAttachTarget attachTarget = CardBuffAttachTarget.Caster,
            bool removeAfterPlay = false,
            string description = "")
        {
            if (string.IsNullOrEmpty(buffId))
            {
                Debug.LogWarning($"[CardData] 添加Buff失败：卡牌 {Id} 的 buffId 为空");
                return this;
            }

            if (isEQ)
            {
                EQBuffChain.Add(new CardBuffStep(
                    buffId,
                    stacks,
                    turns,
                    arg1,
                    arg2,
                    attachTarget,
                    removeAfterPlay,
                    description
                ));
            }

            else
            {
                BuffChain.Add(new CardBuffStep(
                    buffId,
                    stacks,
                    turns,
                    arg1,
                    arg2,
                    attachTarget,
                    removeAfterPlay,
                    description
                ));
            }
            return this;
        }

        /// <summary>
        /// 通用接口。
        /// 用于添加没有单独封装函数的Buff。
        /// </summary>
        public CardData Buff(
            string buffId,
            bool isEQ = false,
            int stacks = 1,
            int turns = 0,
            int arg1 = 1,
            int arg2 = 1,
            CardBuffAttachTarget attachTarget = CardBuffAttachTarget.Caster,
            bool removeAfterPlay = false,
            string description = "")
        {
            AddBuffStep(buffId, isEQ, stacks, turns, arg1, arg2, attachTarget, removeAfterPlay, description);
            return this;
        }

        /// 普通攻击。
        /// 默认 1001 = 攻击Buff。
        public CardData Attack(bool isEQ, int damage, int times = 1)
        {
            AddBuffStep("1001", isEQ, 1, 0, damage, times, CardBuffAttachTarget.Caster, true, $"攻击 {damage}");
            return this;
        }

        /// 普通防御。
        /// 默认 1002 = 防御Buff。
        public CardData Defend(bool isEQ, int block, int times = 1)
        {
            AddBuffStep("1002", isEQ, 1, 0, block, times, CardBuffAttachTarget.Caster, true, $"防御 {block}");
            return this;
        }

        /// 变费用。
        /// 默认 1003 = 变费用。
        public CardData CostChange(bool isEQ, int amount = -1, int times = 1)
        {
            AddBuffStep("1003", isEQ, 1, 0, amount, times, CardBuffAttachTarget.Self, true, $"费用改变 {amount}");
            return this;
        }

        /// 变费用。
        /// 默认 1004 = 伤害次数加1
        public CardData AddAttackTimesBy1(bool isEQ, int stacks = 1)
        {
            AddBuffStep("1004", isEQ, stacks, 99, 1, 1, CardBuffAttachTarget.Self, true, $"伤害次数加1,{stacks}层");
            return this;
        }

        /// 变费用。
        /// 默认 1005 = 防御次数加1
        public CardData AddDefendTimesBy1(bool isEQ, int stacks = 1)
        {
            AddBuffStep("1005", isEQ, stacks, 99, 1, 1, CardBuffAttachTarget.Self, true, $"防御次数加1,{stacks}层");
            return this;
        }

        /// 变费用。
        /// 默认 1006 = 伤害数值加1
        public CardData AddAttackAmountBy1(bool isEQ, int stacks = 1)
        {
            AddBuffStep("1006", isEQ, stacks, 99, 1, 1, CardBuffAttachTarget.Self, true, $"伤害数值加1,{stacks}层");
            return this;
        }

        /// 变费用。
        /// 默认 1007 = 防御数值加1
        public CardData AddDefendAmountBy1(bool isEQ, int stacks = 1)
        {
            AddBuffStep("1007", isEQ, stacks, 99, 1, 1, CardBuffAttachTarget.Self, true, $"防御数值加1,{stacks}层");
            return this;
        }

        /// 施加燃烧。
        /// 默认 1101 = 燃烧Buff。
        public CardData Burn(bool isEQ, int stacks, int turns = 99)
        {
            AddBuffStep("1101", isEQ, stacks, turns, 1, 1, CardBuffAttachTarget.Enemy, false, $"施加燃烧 {stacks}");
            return this;
        }

        /// 施加印记。
        /// 默认 1102 = 印记Buff。
        public CardData Mark(bool isEQ, int stacks, int turns = 99)
        {
            AddBuffStep("1102", isEQ, stacks, turns, 1, 1, CardBuffAttachTarget.Enemy, false, $"施加印记 {stacks}");
            return this;
        }

        /// 获得强壮。
        /// 默认 1103 = 强壮Buff。
        public CardData Strengthen(bool isEQ, int stacks, int turns = 99)
        {
            AddBuffStep("1103", isEQ, stacks, turns, 1, 1, CardBuffAttachTarget.Caster, false, $"获得强壮 {stacks}");
            return this;
        }

        /// 获得坚固。
        /// 默认 1104 = 坚固Buff。
        public CardData Solid(bool isEQ, int stacks, int turns = 99)
        {
            AddBuffStep("1104", isEQ, stacks, turns, 1, 1, CardBuffAttachTarget.Caster, false, $"获得坚固 {stacks}");
            return this;
        }

        /// 施加爆炸。
        /// 默认 1107 = 爆炸Buff。
        public CardData Explode(bool isEQ, int stacks, int turns = 99)
        {
            // 关键修改：removeAfterPlay 设为 true，确保打牌时立即造成伤害，不添加永久 Buff
            AddBuffStep("1107", isEQ, stacks, turns, 1, 1, CardBuffAttachTarget.Enemy, true, $"施加爆炸 {stacks}");
            return this;
        }

        /// 获得献祭。
        /// 默认 1108 = 献祭Buff。
        public CardData Sacrifice(bool isEQ, int damage, int times = 1)
        {
            AddBuffStep("1108", isEQ, 1, 0, damage, times, CardBuffAttachTarget.Caster, false, $"获得献祭 {damage} * {times}");
            return this;
        }

        public CardInstance CreateInstance()
        {
            return new CardInstance(this);
        }

        public override string ToString()
        {
            return $"[{Id}] {Name} cost:{Cost} exhaust:{isExhaust} buffs:{BuffChain.Count}";
        }
        public Sprite Sprite;//卡面
        public AudioClip PlaySfx;

        // =========================
        // 静态注册区
        // =========================

        public static void Register(CardData data)
        {
            if (data == null)
            {
                Debug.LogWarning("[CardData] 注册失败：CardData为空");
                return;
            }

            if (string.IsNullOrEmpty(data.Id))
            {
                Debug.LogWarning("[CardData] 注册失败：卡牌Id为空");
                return;
            }

            if (data.BuffChain == null || data.BuffChain.Count == 0)
            {
                Debug.LogWarning($"[CardData] 注册失败：卡牌 {data.Id} 没有Buff链条");
                return;
            }

            registry[data.Id] = data;

            Debug.Log($"[CardData] 注册卡牌成功：{data}");
        }

        public static bool TryGet(string id, out CardData data)
        {
            EnsureDefaultRegistered();
            return registry.TryGetValue(id, out data);
        }

        public static CardData Get(string id)
        {
            EnsureDefaultRegistered();

            if (registry.TryGetValue(id, out var data))
                return data;

            Debug.LogWarning($"[CardData] 未找到卡牌数据：id={id}");
            return null;
        }
        public Sprite CardFrame;

        public static CardInstance CreateInstance(string id)
        {
            var data = Get(id);

            if (data == null)
                return null;

            return data.CreateInstance();
        }

        public static void ClearRegistry()
        {
            registry.Clear();
            hasRegisteredDefaults = false;
        }
        public static IEnumerable<CardData> GetAllRegistered()
        {
            EnsureDefaultRegistered();
            return registry.Values;
        }
        public static void EnsureDefaultRegistered()
        {
            if (hasRegisteredDefaults)
                return;

            RegisterDefaults();
            LoadRegisteredAssets();
            hasRegisteredDefaults = true;
        }

        private static void LoadRegisteredAssets()
        {
            foreach (var pair in registry)
            {
                if (pair.Value == null)
                    continue;

                if (pair.Value.Sprite == null)
                    pair.Value.Sprite = Resources.Load<Sprite>($"{CardSpriteResourceRoot}/{pair.Key}");

                if (pair.Value.PlaySfx == null)
                    pair.Value.PlaySfx = Resources.Load<AudioClip>($"{CardSfxResourceRoot}/{pair.Key}");
            }
        }

        public static void RegisterDefaults()
        {
            registry.Clear();

            Register(new CardData("2001", "猛击", 2, "造成16点伤害", false, "伤害数值增加2，伤害次数增加1")
                .Attack(false, 16, 1)
                .AddAttackAmountBy1(true, 2)
                .AddAttackTimesBy1(true, 1));

            Register(new CardData("2002", "至高之术", 1, "造成5点伤害，获得6点防御，消耗", true, "伤害数值增加4，防御数值增加4")
                .Attack(false, 5, 1)
                .Defend(false, 6, 1)
                .AddAttackAmountBy1(true, 4)
                .AddDefendAmountBy1(true, 4));

            Register(new CardData("2003", "招架", 1, "获得6点防御", false, "防御次数增加1")
                .Defend(false, 6, 1)
                .AddDefendTimesBy1(true, 1));

            Register(new CardData("2004", "迅捷快攻", 0, "造成5点伤害，消耗", true, "费用减1")
                .Attack(false, 5, 1)
                .CostChange(true, -1));

            Register(new CardData("2005", "轻击", 1, "造成6点伤害", false, "伤害次数增加1")
                .Attack(false, 6, 1)
                .AddAttackTimesBy1(true, 1));

            Register(new CardData("2006", "点火", 1, "造成5点燃烧", false, "造成1次爆炸")
                .Burn(false, 5)
                .Explode(true, 1));

            Register(new CardData("2007", "扳机", 1, "造成3次爆炸，消耗", true, "施加2层印记")
                .Explode(false, 3)
                .Mark(true, 2));

            Register(new CardData("2008", "强壮", 1, "获得1点强壮，消耗", true, "伤害数值加6")
                .Strengthen(false, 1)
                .AddAttackAmountBy1(true, 6));

            Register(new CardData("2009", "舍身", 1, "造成4点伤害3次，献祭3点生命值", false, "施加2层印记")
                .Attack(false, 4, 3)
                .Sacrifice(false, 3, 1)
                .Mark(true, 2));

            Register(new CardData("2010", "九龙注剂", 2, "获得3点强壮，献祭10点生命，消耗", true, "造成5点燃烧，献祭3点生命")
                .Strengthen(false, 3)
                .Sacrifice(false, 10, 1)
                .Burn(true, 5)
                .Sacrifice(true, 3, 1));

            Register(new CardData("2011", "刻印", 2, "施加4层印记", false, "防御数值加7")
                .Mark(false, 4)
                .AddDefendAmountBy1(true, 7));

            Register(new CardData("2012", "雨血", 0, "献祭4点生命，造成12点伤害", false, "献祭2点生命，伤害次数增加2")
                .Sacrifice(false, 4, 1)
                .Attack(false, 12, 1)
                .Sacrifice(true, 2, 1)
                .AddAttackTimesBy1(true, 2));

            Register(new CardData("2013", "调息", 3, "获得30点防御", false, "坚固1层")
                .Defend(false, 30, 1)
                .Solid(true, 1));

            Register(new CardData("2014", "印记防御", 2, "获得4点防御3次，施加1层印记", false, "坚固1层")
                .Defend(false, 4, 3)
                .Mark(false, 1)
                .Solid(true, 1));

            Register(new CardData("2015", "标记", 1, "造成6点伤害，施加1层印记。", false, "造成3点伤害，施加1层印记。")
                .Burn(false, 6)
                .Mark(false, 1)
                .Attack(true, 3, 1)
                .Mark(true, 1));

            Register(new CardData("2016", "火焰盾墙", 1, "增加7点护盾，施加4层燃烧", false, "防御次数增加1，防御数值加3")
                .Defend(false, 7, 1)
                .Burn(false, 4)
                .AddDefendTimesBy1(true, 1)
                .AddDefendAmountBy1(true, 3));

            Register(new CardData("2017", "纳米盾", 0, "增加1点护盾8次", false, "防御次数增加1")
                .Defend(false, 1, 8)
                .AddDefendTimesBy1(true, 1));

            Register(new CardData("2018", "事先准备", 3, "增加7点印记，消耗", true, "造成4点燃烧")
                .Mark(false, 7)
                .Burn(true, 4));

            Register(new CardData("2019", "舍命", 3, "造成8点伤害6次，献祭13点生命值", false, "伤害数值增加2，伤害次数增加2")
                .Attack(false, 8, 6)
                .Sacrifice(false, 13, 1)
                .AddAttackAmountBy1(true, 2)
                .AddAttackTimesBy1(true, 2));

            Register(new CardData("2020", "以血换血", 0, "获得3点防御3次，献祭3点生命值", false, "防御数值加7")
                .Defend(false, 3, 3)
                .Sacrifice(false, 3, 1)
                .AddDefendAmountBy1(true, 7));

            Register(new CardData("2021", "挑击", 0, "造成1点伤害，获得5点防御", false, "防御次数增加1，伤害次数增加1")
                .Attack(false, 1, 1)
                .Defend(false, 5, 1)
                .AddAttackTimesBy1(true, 1)
                .AddDefendTimesBy1(true, 1));

            Register(new CardData("2022", "交击", 2, "造成1点伤害5次，获得1点防御5次", false, "防御次数增加1，伤害次数增加1")
                .Attack(false, 1, 5)
                .Defend(false, 1, 5)
                .AddAttackTimesBy1(true, 1)
                .AddDefendTimesBy1(true, 1));

            Register(new CardData("2023", "曲击", 2, "获得2点坚固和1点强壮", false, "坚固1层")
                .Solid(false, 2)
                .Strengthen(false, 1)
                .Solid(true, 1));

            Register(new CardData("2024", "撇击", 2, "增加3点印记，获得6点防御", false, "施加2层印记")
                .Mark(false, 3)
                .Defend(false, 6, 1)
                .Mark(true, 2));

            Register(new CardData("2025", "怒击", 1, "获得1点强壮，造成5点伤害", false, "获得1点强壮")
                .Strengthen(false, 1)
                .Attack(false, 5, 1)
                .Strengthen(true, 1));

            Register(new CardData("2026", "随击", 0, "造成4次1点伤害", false, "伤害次数增加1")
                .Attack(false, 1, 4)
                .AddAttackTimesBy1(true, 1));

            Register(new CardData("2027", "火刀", 3, "获得1点强壮，造成14点伤害，造成16点燃烧", false, "伤害数值增加5，伤害次数增加1")
                .Strengthen(false, 1)
                .Attack(false, 14, 1)
                .Burn(false, 16)
                .AddAttackAmountBy1(true, 5)
                .AddAttackTimesBy1(true, 1));

            Register(new CardData("2028", "震击", 3, "造成5点伤害，获得10点防御，造成5点印记", false, "防御数值加7")
                .Attack(false, 5, 1)
                .Defend(false, 10, 1)
                .Mark(false, 5)
                .AddDefendAmountBy1(true, 7));

            Register(new CardData("2029", "破釜沉舟", 1, "造成25点伤害，获得-4点强壮", false, "造成4点燃烧")
                .Attack(false, 25, 1)
                .Strengthen(false, -4)
                .Burn(true, 4));

            Register(new CardData("2030", "二次生命", 0, "获得35点防御，获得-5点坚固，消耗", true, "造成4点燃烧")
                .Defend(false, 35, 1)
                .Solid(false, -5)
                .Burn(true, 4));

            Register(new CardData("2031", "愚者式", 2, "获得5点强壮，获得-3点坚固，消耗", true, "造成4点燃烧")
                .Strengthen(false, 5)
                .Solid(false, -3)
                .Burn(true, 4));

            Register(new CardData("2032", "定刀", 2, "获得-1点强壮，获得3点坚固，消耗", true, "造成4点燃烧")
                .Strengthen(false, -1)
                .Solid(false, 3)
                .Burn(true, 4));

            Register(new CardData("2033", "贵妇式", 2, "获得5点坚固，施加20点燃烧，献祭20点血量，消耗", true, "造成5点燃烧，献祭3点生命")
                .Solid(false, 5)
                .Burn(false, 20)
                .Sacrifice(false, 20, 1)
                .Burn(true, 5)
                .Sacrifice(true, 3, 1));

            Register(new CardData("2034", "奥秘", 0, "获得-1点强壮，施加3层印记", false, "施加2层印记")
                .Strengthen(false, -1)
                .Mark(false, 3)
                .Mark(true, 2));

            Register(new CardData("2035", "符咒", 1, "施加2层印记，爆炸1次", false, "施加2层印记")
                .Mark(false, 2)
                .Explode(false, 1)
                .Mark(true, 2));

            Register(new CardData("2036", "子母弹", 2, "施加6层燃烧，爆炸1次", false, "造成1次爆炸")
                .Burn(false, 6)
                .Explode(false, 1)
                .Explode(true, 1));
        }
    }
}
