using System.Collections.Generic;
using UnityEngine;
using CardGame.Data;

public class CardInstance
{
    public int CurrentCost { get; set; }
    public bool isUpgraded { get; set; }
    public bool isEquippedToOther { get; set; }
    public int MaxEquipSlots = 1;

    public int FreeSlots => MaxEquipSlots - EquippedCards.Count;
    public CardData BaseData { get; private set; }
    public string InstanceId { get; private set; }

    public List<CardInstance> EquippedCards { get; } = new List<CardInstance>();
    public List<CardData.CardBuffStep> EffectiveBuffChain { get; private set; } =
        new List<CardData.CardBuffStep>();
    public List<CardData.CardBuffStep> ExtraBuffChain { get; private set; } =
        new List<CardData.CardBuffStep>();
    public List<CardData.CardBuffStep> ExtraEQBuffChain { get; private set; } =
        new List<CardData.CardBuffStep>();

    private static int _counter = 0;

    public CardInstance(CardData data)
    {
        if (data == null)
        {
            Debug.LogError("[CardInstance] CardData is null.");
            return;
        }

        BaseData = data;
        CurrentCost = data.Cost;
        InstanceId = $"{data.Id}_ci_{++_counter}";
        RefreshEffectiveBuffChain();
    }

    public CardInstance Clone()
    {
        var clone = new CardInstance(BaseData)
        {
            CurrentCost = CurrentCost,
            isUpgraded = isUpgraded,
            isEquippedToOther = isEquippedToOther,
            MaxEquipSlots = MaxEquipSlots
        };

        foreach (var extra in ExtraBuffChain)
            clone.ExtraBuffChain.Add(extra);

        foreach (var extra in ExtraEQBuffChain)
            clone.ExtraEQBuffChain.Add(extra);

        foreach (var equipped in EquippedCards)
        {
            if (equipped != null)
                clone.EquippedCards.Add(equipped.Clone());
        }

        clone.RefreshEffectiveBuffChain();
        return clone;
    }

    public bool TryEquip(CardInstance other)
    {
        if (other == null || other == this)
            return false;
        if (FreeSlots <= 0 || other.isEquippedToOther || other.EquippedCards.Count > 0)
            return false;

        EquippedCards.Add(other);
        other.isEquippedToOther = true;
        RefreshEffectiveBuffChain();
        return true;
    }

    public bool TryEquip(CardData otherData, out CardInstance createdEquipInstance)
    {
        createdEquipInstance = null;
        if (otherData == null)
            return false;

        var newEquipCard = new CardInstance(otherData);
        bool success = TryEquip(newEquipCard);
        if (!success)
            return false;

        createdEquipInstance = newEquipCard;
        return true;
    }

    public bool TryUnequip(CardInstance other)
    {
        if (other == null)
            return false;

        bool removed = EquippedCards.Remove(other);
        if (removed)
        {
            other.isEquippedToOther = false;
            RefreshEffectiveBuffChain();
        }

        return removed;
    }

    public void RefreshEffectiveBuffChain()
    {
        CurrentCost = BaseData != null ? BaseData.Cost : CurrentCost;
        EffectiveBuffChain.Clear();

        var sourceSteps = new List<CardData.CardBuffStep>();

        foreach (var eq in EquippedCards)
        {
            if (eq == null)
                continue;

            if (eq.BaseData?.EQBuffChain != null)
                AddClonedSteps(sourceSteps, eq.BaseData.EQBuffChain);

            if (eq.ExtraEQBuffChain != null)
                AddClonedSteps(sourceSteps, eq.ExtraEQBuffChain);
        }

        if (ExtraBuffChain != null)
            AddClonedSteps(sourceSteps, ExtraBuffChain);

        if (BaseData?.BuffChain != null)
            AddClonedSteps(sourceSteps, BaseData.BuffChain);

        var runtimeSteps = new List<CardData.CardBuffStep>();
        var modifierSteps = new List<CardData.CardBuffStep>();
        foreach (var step in sourceSteps)
        {
            if (IsCardModifierStep(step))
                modifierSteps.Add(step);
            else
                runtimeSteps.Add(step);
        }

        ApplyCardModifiers(runtimeSteps, modifierSteps);
        EffectiveBuffChain.AddRange(runtimeSteps);
    }

    public void AddExtraBuff(
        string buffId,
        int stacks = 1,
        int turns = 0,
        int primaryValue = 1,
        int secondaryValue = 1,
        CardBuffAttachTarget attachTarget = CardBuffAttachTarget.Caster,
        bool removeAfterPlay = false,
        string description = "")
    {
        if (string.IsNullOrEmpty(buffId))
            return;

        ExtraBuffChain.Add(new CardData.CardBuffStep(
            buffId,
            stacks,
            turns,
            primaryValue,
            secondaryValue,
            attachTarget,
            removeAfterPlay,
            description));
        RefreshEffectiveBuffChain();
    }

    public void ClearExtraBuffs()
    {
        ExtraBuffChain.Clear();
        RefreshEffectiveBuffChain();
    }

    public List<CardData.CardBuffStep> GetBaseBuffSteps()
    {
        var result = new List<CardData.CardBuffStep>();
        if (BaseData?.BuffChain != null)
            result.AddRange(BaseData.BuffChain);

        return result;
    }

    public List<CardData.CardBuffStep> GetAllBuffSteps()
    {
        RefreshEffectiveBuffChain();
        return EffectiveBuffChain;
    }

    public List<string> GetAllBuffs()
    {
        var ids = new List<string>();
        foreach (var step in GetAllBuffSteps())
        {
            if (!string.IsNullOrEmpty(step.BuffId))
                ids.Add(step.BuffId);
        }

        return ids;
    }

    public override string ToString()
    {
        string cardName = BaseData != null ? BaseData.Name : "NullCard";
        return $"[{InstanceId}] {cardName} cost:{CurrentCost} equip:{EquippedCards.Count}/{MaxEquipSlots} upgraded:{isUpgraded}";
    }

    private static void AddClonedSteps(List<CardData.CardBuffStep> target, List<CardData.CardBuffStep> source)
    {
        if (target == null || source == null)
            return;

        foreach (var step in source)
            target.Add(CloneStep(step));
    }

    private static CardData.CardBuffStep CloneStep(CardData.CardBuffStep step)
    {
        return new CardData.CardBuffStep(
            step.BuffId,
            step.Stacks,
            step.Turns,
            step.PrimaryValue,
            step.SecondaryValue,
            step.AttachTarget,
            step.RemoveAfterPlay,
            step.Description);
    }

    private static bool IsCardModifierStep(CardData.CardBuffStep step)
    {
        if (step.AttachTarget != CardBuffAttachTarget.Self)
            return false;

        switch (step.BuffId)
        {
            case "1003":
            case "1004":
            case "1005":
            case "1006":
            case "1007":
                return true;
            default:
                return false;
        }
    }

    private void ApplyCardModifiers(
        List<CardData.CardBuffStep> runtimeSteps,
        List<CardData.CardBuffStep> modifierSteps)
    {
        foreach (var modifier in modifierSteps)
        {
            int magnitude = modifier.PrimaryValue * Mathf.Max(1, modifier.Stacks);
            switch (modifier.BuffId)
            {
                case "1003":
                    CurrentCost = Mathf.Max(0, CurrentCost + magnitude);
                    break;
                case "1004":
                    ModifyStepSecondaryValue(runtimeSteps, "1001", magnitude);
                    break;
                case "1005":
                    ModifyStepSecondaryValue(runtimeSteps, "1002", magnitude);
                    break;
                case "1006":
                    ModifyStepPrimaryValue(runtimeSteps, "1001", magnitude);
                    break;
                case "1007":
                    ModifyStepPrimaryValue(runtimeSteps, "1002", magnitude);
                    break;
            }
        }
    }

    private static void ModifyStepPrimaryValue(
        List<CardData.CardBuffStep> runtimeSteps,
        string buffId,
        int delta)
    {
        for (int i = 0; i < runtimeSteps.Count; i++)
        {
            var step = runtimeSteps[i];
            if (step.BuffId != buffId)
                continue;

            step.PrimaryValue += delta;
            runtimeSteps[i] = step;
        }
    }

    private static void ModifyStepSecondaryValue(
        List<CardData.CardBuffStep> runtimeSteps,
        string buffId,
        int delta)
    {
        for (int i = 0; i < runtimeSteps.Count; i++)
        {
            var step = runtimeSteps[i];
            if (step.BuffId != buffId)
                continue;

            step.SecondaryValue = Mathf.Max(1, step.SecondaryValue + delta);
            runtimeSteps[i] = step;
        }
    }

    // ---------- 文本构建辅助方法 (供 RunFlowUI 等使用) ----------
    public static string BuildCardSummary(CardInstance card, bool showEquipEffect = false)
    {
        if (card?.BaseData == null) return "未知卡牌";
        string upgradedText = card.isUpgraded ? "  [已升级]" : "";
        string equippedText = card.EquippedCards.Count > 0 ? "  [已装备]" : "";
        string description = showEquipEffect
            ? BuildEquipDescription(card)
            : card.BaseData.Description;
        return $"{card.BaseData.Name}  费用 {card.CurrentCost}{upgradedText}{equippedText}\n{description}";
    }

    public static string BuildEquipDescription(CardInstance card)
    {
        if (card?.BaseData == null)
            return "无装备效果";

        if (!string.IsNullOrWhiteSpace(card.BaseData.EquipDescription))
            return $"装备：{card.BaseData.EquipDescription}";

        if (card.BaseData.EQBuffChain == null || card.BaseData.EQBuffChain.Count == 0)
            return "装备：无特殊效果";

        var descriptions = new List<string>();
        foreach (var step in card.BaseData.EQBuffChain)
        {
            if (!string.IsNullOrWhiteSpace(step.Description))
                descriptions.Add(step.Description);
            else if (!string.IsNullOrWhiteSpace(step.BuffId))
                descriptions.Add($"buff {step.BuffId}");
        }

        return descriptions.Count > 0
            ? $"装备：{string.Join(" | ", descriptions)}"
            : "装备：无特殊效果";
    }
}