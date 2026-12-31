using System;
using CardGame.Data;
//临时事件
namespace CardGame.Combat
{
    /// <summary>
    /// BuffManager通过监听事件驱动buff 需要CombatSystem Invoke
    /// </summary>
    public class CombatEvents
    {
        /// <summary>单位回合开始</summary>
        public event Action<ICombatUnit> OnTurnStart;
        /// <summary>单位回合结束</summary>
        public event Action<ICombatUnit> OnTurnEnd;
        /// <summary>打出卡牌</summary>
        public event Action<ICombatUnit, CardInstance> OnCardPlayed;
        /// <summary>单位受到伤害</summary>
        public event Action<ICombatUnit, ICombatUnit, int> OnDamageTaken;
        /// <summary>战斗开始</summary>
        public event Action<ICombatUnit> OnCombatStart;


        public void InvokeTurnStart(ICombatUnit unit) => OnTurnStart?.Invoke(unit);
        public void InvokeTurnEnd(ICombatUnit unit) => OnTurnEnd?.Invoke(unit);
        public void InvokeCardPlayed(ICombatUnit u, CardInstance c) => OnCardPlayed?.Invoke(u, c);
        public void InvokeDamageTaken(ICombatUnit target, ICombatUnit src, int dmg)
                                                                    => OnDamageTaken?.Invoke(target, src, dmg);
        public void InvokeBattleStart(ICombatUnit unit) => OnCombatStart?.Invoke(unit);
    }
}