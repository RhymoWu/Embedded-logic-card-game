using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Buff数据框架 读取Configuration_Table_Buff
namespace CardGame.Data
{
    public enum EffectTarget
    {
        Self,
        Enemy,
    }
    public enum BuffExpire// buff消失方式
    {
        TurnBased,
        StackBased,
    }
    public enum BuffTrigger// buff触发方式
    {
        OnTurnEnd,      // 回合结束
        OnTurnStart,    // 回合开始
        OnBattleStart,  // 战斗开始
        OnPlay,         // 打出触发
        OnDamaged,      // 受伤
        Passive,        // 被动
    }
    public enum BuffTag
    {
        None = 0,
        CursedBuff = 1 << 0,
        CardBuff = 1 << 1,
        RoleBuff = 1 << 2,
        Negative = 1 << 3,
        Positive = 1 << 4,
    }

    [System.Serializable]
    public class BuffData
    {
        public string Id;
        public string Name;
        public BuffExpire ExpireType;
        public BuffTrigger TriggerType;
        public EffectTarget Target;
        public string RawValue;
        public string Description;
        public bool isShow;
        public BuffTag Tag;

        public int PrimaryValue;
        public int SecondaryValue;
        public string StringValue;

        public void ParseValues()
        {
            if (string.IsNullOrEmpty(RawValue)) return;

            if (!char.IsDigit(RawValue[0]) && RawValue[0] != '-')
            {
                StringValue = RawValue;
                return;
            }

            if (RawValue.Contains("|"))
            {
                var parts = RawValue.Split('|');
                int.TryParse(parts[0], out PrimaryValue);
                if (parts.Length > 1) int.TryParse(parts[1], out SecondaryValue);
            }
            else
            {
                int.TryParse(RawValue, out PrimaryValue);
                SecondaryValue = 1;
            }
        }

        public bool HasTag(BuffTag tag) => (Tag & tag) != 0;
    }

    public class BuffInstance
    {
        public BuffData BaseData { get; private set; }
        public string InstanceId { get; private set; }
        public int StackCount { get; set; }
        public int TurnCount { get; set; }
        public bool IsExpired { get; private set; }

        /// <summary>运行时覆盖的主数值，0 表示不覆盖，使用 BaseData.PrimaryValue</summary>
        public int PrimaryValueOverride { get; private set; }
        /// <summary>运行时覆盖的次级值，0 表示不覆盖</summary>
        public int SecondaryValueOverride { get; private set; }
        /// <summary>用于一次性效果：触发后立即移除自身</summary>
        public bool RemoveAfterExecution { get; set; }

        /// <summary>实际主数值（考虑覆盖）</summary>
        public int EffectiveValue =>
            (PrimaryValueOverride != 0 ? PrimaryValueOverride : BaseData.PrimaryValue) * StackCount;

        public int PrimaryValue
        {
            get => PrimaryValueOverride != 0 ? PrimaryValueOverride : BaseData.PrimaryValue;
            set => PrimaryValueOverride = value;
        }

        public int SecondaryValue
        {
            get => SecondaryValueOverride != 0 ? SecondaryValueOverride : BaseData.SecondaryValue;
            set => SecondaryValueOverride = value;
        }

        private static int _counter = 0;

        public BuffInstance(BuffData data, int stacks = 1, int turns = 0,
            int primaryValue = 0, int secondaryValue = 0, bool removeAfterExecution = false)
        {
            BaseData = data;
            StackCount = stacks;
            TurnCount = turns;
            PrimaryValueOverride = primaryValue;
            SecondaryValueOverride = secondaryValue;
            RemoveAfterExecution = removeAfterExecution;
            InstanceId = $"{data.Id}_bi_{++_counter}";
        }

        public void AddStack(int amount)
        {
            StackCount += amount;
            CheckExpire();
        }

        public void ReduceStack(int amount)
        {
            StackCount = Mathf.Max(0, StackCount - amount);
            CheckExpire();
        }

        public void TickTurn()
        {
            if (BaseData.ExpireType == BuffExpire.TurnBased)
            {
                TurnCount--;
                CheckExpire();
            }
        }

        private void CheckExpire()
        {
            switch (BaseData.ExpireType)
            {
                case BuffExpire.StackBased:
                    if (StackCount <= 0) IsExpired = true;
                    break;
                case BuffExpire.TurnBased:
                    if (TurnCount <= 0) IsExpired = true;
                    break;
            }
        }

        public void ForceExpire() => IsExpired = true;

        public override string ToString() =>
            $"[Buff:{BaseData.Name} stacks:{StackCount} turns:{TurnCount} expired:{IsExpired}]";
    }
}
