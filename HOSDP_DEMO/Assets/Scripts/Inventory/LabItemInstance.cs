using System;
using System.Collections.Generic;

// 一次实验摆放的运行时实例。效果挂在实例上，背包仍显示目录里的基础重量。
public sealed class LabItemInstance
{
    private readonly HashSet<string> appliedSpells = new HashSet<string>(StringComparer.Ordinal);

    public LabItemInstance(AlchemyItem item)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
    }

    public AlchemyItem Item { get; }

    // 0 表示没有减重，1 表示 100% 减重。
    public decimal Lightness { get; private set; }

    public float BaseWeight => Item.weight;
    public float CurrentWeight => WeightAt(Lightness);

    internal bool TryApplyLightness(string spellId, decimal amount)
    {
        if (amount <= 0m || BaseWeight <= 0f || appliedSpells.Contains(spellId))
            return false;

        var next = Math.Min(1m, Lightness + amount);
        if (WeightAt(next) == CurrentWeight)
            return false;

        Lightness = next;
        appliedSpells.Add(spellId);
        return true;
    }

    private float WeightAt(decimal lightness) => BaseWeight * (float)(1m - lightness);
}
