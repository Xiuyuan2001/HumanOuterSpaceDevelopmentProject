using System;

public enum LabItemCategory
{
    Equipment,
    Sample
}

// 一次实验摆放的运行时实例。效果挂在实例上，背包仍显示目录里的基础重量。
public sealed class LabItemInstance
{
    public LabItemInstance(AlchemyItem item)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
    }

    public AlchemyItem Item { get; }

    // 0 表示没有减重，1 表示 100% 减重。
    public decimal Lightness { get; private set; }

    public float BaseWeight => Item.weight;
    public float CurrentWeight => (float)((decimal)Item.weight * (1m - Lightness));

    public LabItemCategory Category =>
        Item.IsStandaloneFacility ? LabItemCategory.Equipment : LabItemCategory.Sample;

    internal bool TryApplyLightness(decimal amount)
    {
        if (amount <= 0m)
            return false;

        var next = Math.Min(1m, Lightness + amount);
        if (next == Lightness)
            return false;

        Lightness = next;
        return true;
    }
}
