using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Buff原子行为 复杂buff为多个原子buff的组合
namespace CardGame.Combat
{
    public enum AtomicBuff//原子buff枚举
    {
        /// <summary>对目标造成主数值*层数伤害</summary>
        DealDamage,
        /// <summary>对持有者自身造成伤害</summary>
        DealDamageToOwner,
        /// <summary>对目标造成固定伤害 不受层数影响</summary>
        DealFlatDamage,
        /// <summary>目标获得主数值*层数格挡</summary>
        GainBlock,
        /// <summary>目标获得固定值格挡</summary>
        GainFlatBlock,
        /// <summary>治疗主数值*层数血量</summary>
        Heal,
        /// <summary>层数减半 向下取整</summary>
        HalveStacks,
        /// <summary>清空层数</summary>
        RemoveAllStacks,
        /// <summary>层数减少固定值</summary>
        ReduceStacksByFlat,
        /// <summary>给目标施加一个buff 可以是自己可以是敌人</summary>
        ApplyBuff,
        /// <summary>修改当前费用 不能为负数</summary>
        ModifyMp,
        None,//占位符
    }
    public enum ConditionType//原子buff执行条件
    {
        /// <summary>直接执行</summary>
        None,
        /// <summary>当前层数>=目标层数</summary>
        StacksGreaterEqual,
        /// <summary>当前层数<=目标层数</summary>
        StacksLessEqual,
    }
    public enum ValueSource
    {
        /// <summary>默认值 primaryValue*自身层数</summary>
        SelfStacks,
        /// <summary>读取目标指定buffId的层数</summary>
        TargetBuffStacks,
    }

    public class AtomicAction
    {
        public AtomicBuff Type { get; set; }
        public ConditionType Condition { get; set; } = ConditionType.None;
        public ValueSource ValueSource { get; set; } = ValueSource.SelfStacks;
        public int ConditionThreshold { get; set; } = 0;
        public int FlatValue { get; set; } = 0;//固定值buff数值字段
        public string BuffId { get; set; } = "";//关联buffId

        public override string ToString() =>
            Condition == ConditionType.None
                ? $"[{Type}]"
                : $"[IF {Condition}>={ConditionThreshold} THEN {Type}]";
    }
    public class ActionChain//行为链 按照列表顺序触发buff
    {
        public List<AtomicAction> Actions { get; } = new List<AtomicAction>();

        public ActionChain Add(AtomicAction action)
        {
            Actions.Add(action);
            return this;
        }
        public ActionChain DealDamage() =>
            Add(new AtomicAction { Type = AtomicBuff.DealDamage });

        public ActionChain DealFlatDamage(int value) =>
            Add(new AtomicAction { Type = AtomicBuff.DealFlatDamage, FlatValue = value });

        public ActionChain GainBlock() =>
            Add(new AtomicAction { Type = AtomicBuff.GainBlock });

        public ActionChain HalveStacks() =>
            Add(new AtomicAction { Type = AtomicBuff.HalveStacks });

        public ActionChain RemoveAllStacks() =>
            Add(new AtomicAction { Type = AtomicBuff.RemoveAllStacks });

        public ActionChain ApplyBuff(string buffId) =>
            Add(new AtomicAction { Type = AtomicBuff.ApplyBuff, BuffId = buffId });

        public ActionChain IfStacksGE(int threshold, AtomicAction then) =>
            Add(new AtomicAction
            {
                Type = then.Type,
                FlatValue = then.FlatValue,
                BuffId = then.BuffId,
                Condition = ConditionType.StacksGreaterEqual,
                ConditionThreshold = threshold,
            });
    }
}
