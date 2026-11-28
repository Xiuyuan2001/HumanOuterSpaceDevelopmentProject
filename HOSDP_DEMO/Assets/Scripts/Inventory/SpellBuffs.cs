using System;
using System.Globalization;

// 当前只支持变轻，器材和样本共用实验设施词条。
internal readonly struct SpellBuffs
{
    public SpellBuffs(AlchemyItem item)
    {
        decimal lightness = 0m;
        if (item.kind == BagKind.Spell && item.buffs != null)
            foreach (var buff in item.buffs)
                lightness += (decimal)buff.amount;

        Lightness = Math.Min(1m, lightness);
    }

    public decimal Lightness { get; }
    public bool IsEmpty => Lightness == 0m;

    public string Summary => IsEmpty
        ? string.Empty
        : $"变轻 · 实验设施 −{(Lightness * 100m).ToString("0.##", CultureInfo.InvariantCulture)}%";
}
