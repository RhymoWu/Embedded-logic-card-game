using System.Collections.Generic;
using CardGame.Data;
//  战斗单位
namespace CardGame.Combat
{
    public interface ICombatUnit
    {
        string UnitId { get; }
        string UnitName { get; }
        int CurrentHp { get; }
        int MaxHp { get; }
        int CurrentBlock { get; }
        bool IsAlive { get; }
        
        void TakeDamage(int amount);
        void Heal(int amount);
        void GainBlock(int amount);
        void ModifyMp(int delta);
        void Die();
        
        //Buff管理
        List<BuffInstance> Buffs { get; }
        void AddBuff(BuffInstance buff);
        void RemoveBuff(BuffInstance buff);
        void ApplyBuff(ICombatUnit target, string buffId, int stacks=1, int turns=0);
        void ApplyBuff(ICombatUnit target, string buffId, int stacks=1, int turns=0, int arg1 = 1, int arg2 = 1);
    }
}