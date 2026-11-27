using System;
using System.Collections.Generic;
using System.Globalization;

internal readonly struct SpellBuff
{
    public SpellBuffType Type => SpellBuffType.Lightness;
    public LabBuffTarget Target { get; }
    public decimal Amount { get; }

    public SpellBuff(LabBuffTarget target, decimal amount)
    {
        Target = target;
        Amount = amount;
    }
}

// 一个符咒实际携带的变轻效果。器材和样本各汇总为一条，便于库存比较与分格。
internal sealed class SpellBuffs : IEquatable<SpellBuffs>
{
    public static readonly SpellBuffs Empty = new SpellBuffs(0m, 0m);
    private readonly decimal equipment;
    private readonly decimal sample;

    public IReadOnlyList<SpellBuff> Effects { get; }
    public bool IsEmpty => equipment <= 0m && sample <= 0m;

    public SpellBuffs(decimal equipment, decimal sample)
    {
        this.equipment = equipment;
        this.sample = sample;

        var effects = new List<SpellBuff>();
        if (equipment > 0m && equipment == sample)
            effects.Add(new SpellBuff(LabBuffTarget.Both, equipment));
        else
        {
            if (equipment > 0m)
                effects.Add(new SpellBuff(LabBuffTarget.Equipment, equipment));
            if (sample > 0m)
                effects.Add(new SpellBuff(LabBuffTarget.Sample, sample));
        }

        Effects = effects.AsReadOnly();
    }

    public decimal LightnessFor(LabBuffTarget target) =>
        target == LabBuffTarget.Equipment ? equipment : sample;

    public decimal LightnessFor(LabItemCategory category) =>
        category == LabItemCategory.Equipment ? equipment : sample;

    public string Summary
    {
        get
        {
            if (IsEmpty)
                return string.Empty;

            var parts = new List<string>();
            if (equipment > 0m)
                parts.Add($"器材减重 {Percent(equipment)}");
            if (sample > 0m)
                parts.Add($"样本减重 {Percent(sample)}");
            return string.Join(" · ", parts);
        }
    }

    private static string Percent(decimal value) =>
        (value * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    public bool Equals(SpellBuffs other) =>
        other != null && equipment == other.equipment && sample == other.sample;

    public override bool Equals(object obj) => obj is SpellBuffs other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(equipment, sample);
}
