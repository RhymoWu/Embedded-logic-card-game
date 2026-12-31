using System.Collections.Generic;
using UnityEngine;
using CardGame.Data;
using CardGame.Combat;

namespace CardGame.Core
{
    public class BuffManager
    {
        private readonly CombatEvents _events;
        private readonly DataBase _db;
        private readonly Dictionary<string, ActionChain> _chainRegistry =
            new Dictionary<string, ActionChain>();

        private Player _playerUnit;
        private MonsterInstance _currentEnemy;

        public BuffManager(CombatEvents events, DataBase db)
        {
            _events = events;
            _db = db;

            RegisterAllChains();
            SubscribeEvents();
        }

        public void SetPlayerUnit(Player player)
        {
            _playerUnit = player;
        }

        public void SetCurrentEnemy(MonsterInstance enemy)
        {
            _currentEnemy = enemy;
            if (_playerUnit != null)
                _playerUnit.currentEnemy = enemy;
        }

        public void AddBuff(
            ICombatUnit unit,
            string buffId,
            int stacks = 1,
            int turns = 0,
            int? primaryValue = null,
            int? secondaryValue = null,
            bool removeAfterPlay = false,
            bool immediateExecute = false,
            ICombatUnit sourceUnit = null)
        {
            if (unit == null || string.IsNullOrEmpty(buffId))
                return;

            var data = _db.GetBuff(buffId);
            if (data == null)
            {
                Debug.LogWarning($"[BuffManager] Missing buff data: {buffId}");
                return;
            }

            sourceUnit ??= unit;

            if (immediateExecute && data.TriggerType == BuffTrigger.OnPlay)
            {
                var instant = CreateBuffInstance(data, stacks, turns, primaryValue, secondaryValue, removeAfterPlay);
                var target = ResolveTarget(data.Target, sourceUnit, unit == sourceUnit ? null : unit);
                ExecuteChain(GetChain(buffId), instant, sourceUnit, target);
                // 即时执行后不再添加 Buff，直接返回
                return;
            }

            UpsertBuff(unit, data, stacks, turns, primaryValue, secondaryValue, removeAfterPlay);
            ProcessPassiveBuffs(unit);
        }

        public void RemoveBuff(ICombatUnit unit, string buffId)
        {
            if (unit == null || string.IsNullOrEmpty(buffId))
                return;

            var existing = unit.Buffs.Find(b => b.BaseData.Id == buffId);
            if (existing == null)
                return;

            existing.ForceExpire();
            CleanExpiredBuffs(unit);
        }

        public void UnsubscribeEvents()
        {
            _events.OnTurnStart -= HandleTurnStart;
            _events.OnTurnEnd -= HandleTurnEnd;
            _events.OnCardPlayed -= HandleCardPlayed;
            _events.OnCombatStart -= HandleBattleStart;
        }

        private void SubscribeEvents()
        {
            _events.OnTurnStart += HandleTurnStart;
            _events.OnTurnEnd += HandleTurnEnd;
            _events.OnCardPlayed += HandleCardPlayed;
            _events.OnCombatStart += HandleBattleStart;
        }

        private void HandleTurnStart(ICombatUnit unit)
        {
            ExecuteBuffsForTrigger(unit, BuffTrigger.OnTurnStart, null);
        }

        private void HandleTurnEnd(ICombatUnit unit)
        {
            ExecuteBuffsForTrigger(unit, BuffTrigger.OnTurnEnd, null);
            TickTurnBuffs(unit);
        }

        private void HandleCardPlayed(ICombatUnit unit, CardInstance card)
        {
            ExecuteBuffsForTrigger(unit, BuffTrigger.OnPlay, null);
        }

        private void HandleBattleStart(ICombatUnit unit)
        {
            ExecuteBuffsForTrigger(unit, BuffTrigger.OnBattleStart, null);
        }

        private void UpsertBuff(
            ICombatUnit unit,
            BuffData data,
            int stacks,
            int turns,
            int? primaryValue,
            int? secondaryValue,
            bool removeAfterPlay)
        {
            var existing = unit.Buffs.Find(b => b.BaseData.Id == data.Id);
            if (existing != null)
            {
                existing.AddStack(stacks);
                if (turns > 0)
                    existing.TurnCount += turns;
                if (primaryValue.HasValue)
                    existing.PrimaryValue = primaryValue.Value;
                if (secondaryValue.HasValue)
                    existing.SecondaryValue = secondaryValue.Value;
                existing.RemoveAfterExecution |= removeAfterPlay;
                return;
            }

            unit.AddBuff(CreateBuffInstance(data, stacks, turns, primaryValue, secondaryValue, removeAfterPlay));
        }

        private BuffInstance CreateBuffInstance(
            BuffData data,
            int stacks,
            int turns,
            int? primaryValue,
            int? secondaryValue,
            bool removeAfterPlay)
        {
            return new BuffInstance(
                data,
                stacks,
                turns,
                primaryValue ?? 0,
                secondaryValue ?? 0,
                removeAfterPlay);
        }

        private ActionChain GetChain(string buffId)
        {
            if (_chainRegistry.TryGetValue(buffId, out var chain))
                return chain;

            Debug.LogWarning($"[BuffManager] Missing action chain for {buffId}");
            return null;
        }

        private void ExecuteBuffsForTrigger(ICombatUnit owner, BuffTrigger trigger, ICombatUnit other)
        {
            if (owner == null)
                return;

            var snapshot = new List<BuffInstance>(owner.Buffs);
            foreach (var buffInst in snapshot)
            {
                if (buffInst.IsExpired || buffInst.BaseData.TriggerType != trigger)
                    continue;

                ExecuteChain(
                    GetChain(buffInst.BaseData.Id),
                    buffInst,
                    owner,
                    ResolveTarget(buffInst.BaseData.Target, owner, other));
            }

            CleanExpiredBuffs(owner);
        }

        private int ResolveValue(AtomicAction action, BuffInstance buff, ICombatUnit owner, ICombatUnit target)
        {
            switch (action.ValueSource)
            {
                case ValueSource.TargetBuffStacks:
                    if (target == null || string.IsNullOrEmpty(action.BuffId))
                        return 0;

                    var targetBuff = target.Buffs.Find(b => b.BaseData.Id == action.BuffId);
                    return buff.PrimaryValue * (targetBuff?.StackCount ?? 0);
                case ValueSource.SelfStacks:
                default:
                    return buff.PrimaryValue * buff.StackCount;
            }
        }

        private int GetBuffStacks(ICombatUnit unit, string buffId)
        {
            if (unit == null || string.IsNullOrEmpty(buffId))
                return 0;

            var buff = unit.Buffs.Find(b => b.BaseData.Id == buffId);
            return buff?.StackCount ?? 0;
        }

        private int GetRepeatCount(BuffInstance buff)
        {
            return Mathf.Max(1, buff.SecondaryValue);
        }

        private int GetDamagePerHit(BuffInstance buff, ICombatUnit owner)
        {
            int strengthen = GetBuffStacks(owner, "1103");
            return Mathf.Max(0, buff.PrimaryValue + strengthen);
        }

        private int GetBlockPerGain(BuffInstance buff, ICombatUnit owner)
        {
            int solid = GetBuffStacks(owner, "1104");
            return Mathf.Max(0, buff.PrimaryValue + solid);
        }

        private void ExecuteChain(ActionChain chain, BuffInstance buff, ICombatUnit owner, ICombatUnit target)
        {
            if (chain == null || buff == null || owner == null)
                return;

            foreach (var action in chain.Actions)
            {
                if (!CheckCondition(action, buff))
                    continue;

                ExecuteAction(action, buff, owner, target);
            }

            if (buff.RemoveAfterExecution && !buff.IsExpired)
                buff.ForceExpire();
        }

        private void ExecuteAction(AtomicAction action, BuffInstance buff, ICombatUnit owner, ICombatUnit target)
        {
            switch (action.Type)
            {
                case AtomicBuff.DealDamage:
                    if (target == null)
                        break;

                    // 特殊源：基于目标身上某 Buff 层数（爆炸）
                    if (action.ValueSource == ValueSource.TargetBuffStacks)
                    {
                        target.TakeDamage(ResolveValue(action, buff, owner, target));
                        break;
                    }

                    // 攻击类 buff（1001）受 Strengthen 影响
                    if (buff.BaseData.Id == "1001")
                    {
                        int damagePerHit = GetDamagePerHit(buff, owner);
                        for (int i = 0; i < GetRepeatCount(buff); i++)
                            target.TakeDamage(damagePerHit);
                    }
                    else
                    {
                        // 持续伤害类 buff（如燃烧 1101）：直接按 层数 × 主数值 计算
                        int totalDamage = buff.PrimaryValue * buff.StackCount;
                        target.TakeDamage(totalDamage);
                    }
                    break;

                case AtomicBuff.DealDamageToOwner:
                    {
                        int selfDamage = Mathf.Max(0, buff.PrimaryValue);
                        for (int i = 0; i < GetRepeatCount(buff); i++)
                            owner.TakeDamage(selfDamage);
                        break;
                    }
                case AtomicBuff.DealFlatDamage:
                    target?.TakeDamage(action.FlatValue);
                    break;
                case AtomicBuff.GainBlock:
                    owner.GainBlock(GetBlockPerGain(buff, owner) * GetRepeatCount(buff));
                    break;
                case AtomicBuff.GainFlatBlock:
                    owner.GainBlock(action.FlatValue);
                    break;
                case AtomicBuff.Heal:
                    owner.Heal(buff.PrimaryValue * buff.StackCount);
                    break;
                case AtomicBuff.HalveStacks:
                    {
                        int newStacks = buff.StackCount / 2;
                        buff.ReduceStack(buff.StackCount - newStacks);
                        break;
                    }
                case AtomicBuff.RemoveAllStacks:
                    buff.ForceExpire();
                    break;
                case AtomicBuff.ReduceStacksByFlat:
                    buff.ReduceStack(action.FlatValue);
                    break;
                case AtomicBuff.ApplyBuff:
                    if (!string.IsNullOrEmpty(action.BuffId))
                        AddBuff(target ?? owner, action.BuffId, buff.StackCount, sourceUnit: owner);
                    break;
                case AtomicBuff.ModifyMp:
                    owner.ModifyMp(action.FlatValue);
                    break;
                case AtomicBuff.None:
                    break;
                default:
                    Debug.LogWarning($"[BuffManager] Unhandled atomic buff: {action.Type}");
                    break;
            }
        }

        private bool CheckCondition(AtomicAction action, BuffInstance buff)
        {
            switch (action.Condition)
            {
                case ConditionType.None:
                    return true;
                case ConditionType.StacksGreaterEqual:
                    return buff.StackCount >= action.ConditionThreshold;
                case ConditionType.StacksLessEqual:
                    return buff.StackCount <= action.ConditionThreshold;
                default:
                    return true;
            }
        }

        private ICombatUnit ResolveTarget(EffectTarget targetType, ICombatUnit owner, ICombatUnit other)
        {
            return targetType switch
            {
                EffectTarget.Self => owner,
                EffectTarget.Enemy => other ?? ResolveEnemyFor(owner),
                _ => owner,
            };
        }

        private ICombatUnit ResolveEnemyFor(ICombatUnit owner)
        {
            if (owner == null)
                return null;

            if (ReferenceEquals(owner, _playerUnit))
                return _currentEnemy;

            if (ReferenceEquals(owner, _currentEnemy))
                return _playerUnit;

            if (owner is Player playerOwner)
                return playerOwner.currentEnemy ?? _currentEnemy;

            if (owner is MonsterInstance monsterOwner)
                return monsterOwner.combatManager?.player ?? _playerUnit;

            return null;
        }

        private void ProcessPassiveBuffs(ICombatUnit owner)
        {
            if (owner == null)
                return;

            var snapshot = new List<BuffInstance>(owner.Buffs);
            foreach (var buffInst in snapshot)
            {
                if (buffInst.IsExpired || buffInst.BaseData.TriggerType != BuffTrigger.Passive)
                    continue;

                ExecuteChain(
                    GetChain(buffInst.BaseData.Id),
                    buffInst,
                    owner,
                    ResolveTarget(buffInst.BaseData.Target, owner, null));
            }

            CleanExpiredBuffs(owner);
        }

        private void TickTurnBuffs(ICombatUnit unit)
        {
            var snapshot = new List<BuffInstance>(unit.Buffs);
            foreach (var buff in snapshot)
            {
                if (buff.IsExpired)
                    continue;

                buff.TickTurn();
            }

            CleanExpiredBuffs(unit);
        }

        private void CleanExpiredBuffs(ICombatUnit unit)
        {
            if (unit == null)
                return;

            unit.Buffs.RemoveAll(b => b.IsExpired);
        }

        private void RegisterAllChains()
        {
            Register("1001", new ActionChain()
                .DealDamage()
                .RemoveAllStacks());

            Register("1002", new ActionChain()
                .GainBlock()
                .RemoveAllStacks());

            // 燃烧：造成伤害后层数减半
            Register("1101", new ActionChain()
                .DealDamage()
                .HalveStacks());

            // 印记：≥10 层时造成 50 固定伤害并清空
            Register("1102", new ActionChain()
                .IfStacksGE(10, new AtomicAction { Type = AtomicBuff.DealFlatDamage, FlatValue = 50 })
                .IfStacksGE(10, new AtomicAction { Type = AtomicBuff.RemoveAllStacks }));

            Register("1103", new ActionChain());
            Register("1104", new ActionChain());

            Register("1105", new ActionChain()
                .ApplyBuff("1103")
                .RemoveAllStacks());

            Register("1106", new ActionChain()
                .ApplyBuff("1104")
                .RemoveAllStacks());

            // 爆炸：根据目标燃烧层数造成伤害，然后移除自身
            Register("1107", new ActionChain()
                .Add(new AtomicAction
                {
                    Type = AtomicBuff.DealDamage,
                    ValueSource = ValueSource.TargetBuffStacks,
                    BuffId = "1101"
                })
                .RemoveAllStacks());

            Register("1108", new ActionChain()
                .Add(new AtomicAction { Type = AtomicBuff.DealDamageToOwner })
                .RemoveAllStacks());
        }

        private void Register(string buffId, ActionChain chain)
        {
            _chainRegistry[buffId] = chain;
        }
    }
}