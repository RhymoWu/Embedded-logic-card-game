using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CardGame.Data;

namespace CardGame.Core
{
    public class DataBase
    {
        public Dictionary<string, CardData> Cards { get; } = new Dictionary<string, CardData>();
        public Dictionary<string, BuffData> Buffs { get; } = new Dictionary<string, BuffData>();

        public void LoadAll(TextAsset cardCsv, TextAsset buffCsv, TextAsset monsterCsv)
        {
            LoadBuffs(buffCsv);
            LoadCards(cardCsv);
            LoadMonsters(monsterCsv);
        }

        public CardData GetCard(string id) => Cards.TryGetValue(id, out var value) ? value : null;
        public BuffData GetBuff(string id) => Buffs.TryGetValue(id, out var value) ? value : null;

        public IEnumerable<CardData> GetAllCards() => Cards.Values;

        public IEnumerable<BuffData> GetBuffsByTag(BuffTag tag) =>
            Buffs.Values.Where(b => b.HasTag(tag));

        public List<BuffData> GetRandomCursedBuffs(int count)
        {
            return Buffs.Values
                .Where(b => b.HasTag(BuffTag.CursedBuff))
                .OrderBy(_ => UnityEngine.Random.value)
                .Take(count)
                .ToList();
        }

        private void LoadBuffs(TextAsset csv)
        {
            Buffs.Clear();

            foreach (var row in ParseCSV(csv))
            {
                var buff = new BuffData
                {
                    Id = row["id"],
                    Name = row["name"],
                    RawValue = row["value"],
                    Description = row["description"],
                    isShow = row["is_show"] == "true",
                };

                System.Enum.TryParse(row["expire_type"], out buff.ExpireType);
                System.Enum.TryParse(row["trigger_timing"], out buff.TriggerType);
                System.Enum.TryParse(row["target"], out buff.Target);

                buff.Tag = BuffTag.None;
                if (row.TryGetValue("tags", out var tagStr))
                {
                    foreach (var item in tagStr.Split('|'))
                    {
                        if (System.Enum.TryParse(item.Trim(), out BuffTag tag))
                            buff.Tag |= tag;
                    }
                }

                buff.ParseValues();
                Buffs[buff.Id] = buff;
            }

            if (Buffs.Count == 0)
                LoadDefaultBuffs();

            Debug.Log($"[DataBase] Loaded {Buffs.Count} buffs.");
        }

        private void LoadDefaultBuffs()
        {
            RegisterBuff("1001", "Attack", BuffExpire.StackBased, BuffTrigger.OnPlay, EffectTarget.Enemy, "1|1",
                "Deal damage.", BuffTag.CardBuff);
            RegisterBuff("1002", "Block", BuffExpire.StackBased, BuffTrigger.OnPlay, EffectTarget.Self, "1|1",
                "Gain block.", BuffTag.CardBuff);
            RegisterBuff("1101", "Burn", BuffExpire.TurnBased, BuffTrigger.OnTurnStart, EffectTarget.Self, "1|1",
                "Take damage and halve stacks.", BuffTag.RoleBuff | BuffTag.Negative);
            RegisterBuff("1102", "Mark", BuffExpire.TurnBased, BuffTrigger.OnTurnEnd, EffectTarget.Self, "1|1",
                "Explode at 10 stacks.", BuffTag.RoleBuff | BuffTag.Negative);
            RegisterBuff("1103", "Strengthen", BuffExpire.TurnBased, BuffTrigger.Passive, EffectTarget.Self, "1|1",
                "Increase outgoing damage.", BuffTag.RoleBuff | BuffTag.Positive);
            RegisterBuff("1104", "Solid", BuffExpire.TurnBased, BuffTrigger.Passive, EffectTarget.Self, "1|1",
                "Increase gained block.", BuffTag.RoleBuff | BuffTag.Positive);
            RegisterBuff("1105", "Strengthen Once", BuffExpire.StackBased, BuffTrigger.OnPlay, EffectTarget.Self, "1|1",
                "Apply Strengthen.", BuffTag.CardBuff | BuffTag.Positive);
            RegisterBuff("1106", "Solid Once", BuffExpire.StackBased, BuffTrigger.OnPlay, EffectTarget.Self, "1|1",
                "Apply Solid.", BuffTag.CardBuff | BuffTag.Positive);
            RegisterBuff("1107", "Explode", BuffExpire.StackBased, BuffTrigger.OnPlay, EffectTarget.Enemy, "1|1",
                "Deal damage based on target Burn stacks.", BuffTag.CardBuff | BuffTag.Positive);
            RegisterBuff("1108", "Sacrifice", BuffExpire.StackBased, BuffTrigger.OnPlay, EffectTarget.Self, "1|1",
                "Deal damage to self.", BuffTag.CardBuff | BuffTag.Negative);
        }

        private void RegisterBuff(
            string id,
            string name,
            BuffExpire expireType,
            BuffTrigger triggerType,
            EffectTarget target,
            string rawValue,
            string description,
            BuffTag tag,
            bool isShow = true)
        {
            var buff = new BuffData
            {
                Id = id,
                Name = name,
                ExpireType = expireType,
                TriggerType = triggerType,
                Target = target,
                RawValue = rawValue,
                Description = description,
                Tag = tag,
                isShow = isShow
            };

            buff.ParseValues();
            Buffs[buff.Id] = buff;
        }

        private void LoadCards(TextAsset csv)
        {
            LoadCardsFromRegistry();
        }

        private void LoadCardsFromRegistry()
        {
            Cards.Clear();
            CardData.EnsureDefaultRegistered();

            foreach (var card in CardData.GetAllRegistered())
            {
                if (card != null && !string.IsNullOrEmpty(card.Id))
                    Cards[card.Id] = card;
            }

            Debug.Log($"[DataBase] Loaded {Cards.Count} cards from registry.");
        }

        private void LoadMonsters(TextAsset csv)
        {
        }

        private List<Dictionary<string, string>> ParseCSV(TextAsset csv)
        {
            var result = new List<Dictionary<string, string>>();
            if (csv == null)
                return result;

            var lines = csv.text.Split('\n');
            if (lines.Length < 2)
                return result;

            var headers = lines[0].Trim().Split(',');
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (string.IsNullOrEmpty(line))
                    continue;

                var values = line.Split(',');
                var row = new Dictionary<string, string>();
                for (int j = 0; j < headers.Length && j < values.Length; j++)
                    row[headers[j].Trim()] = values[j].Trim();

                result.Add(row);
            }

            return result;
        }
    }
}
