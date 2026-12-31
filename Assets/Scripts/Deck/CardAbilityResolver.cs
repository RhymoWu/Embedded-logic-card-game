using UnityEngine;
using CardGame.Data;

public class CardAbilityResolver
{
    public void Resolve(CardInstance card)
    {
        Debug.Log($"开始结算卡牌效果：{card.BaseData.Name}");

        foreach (string buffId in card.GetAllBuffs())
        {
            Debug.Log($"触发 Buff：{buffId}");

            // 这里以后可以改成：
            // BuffSystem.ApplyBuff(buffId);
            // DamageSystem.DealDamage(...);
            // Player.AddBlock(...);
        }

    }
}