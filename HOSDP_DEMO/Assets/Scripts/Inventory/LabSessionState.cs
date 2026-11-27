using System;
using System.Collections.Generic;
using UnityEngine;

public enum ScaleComparisonResult
{
    Empty,
    LeftHeavier,
    RightHeavier,
    Balanced
}

public enum LabLayoutMode
{
    Single,
    Triple
}

public enum LabSlotRole
{
    Single,
    Equipment,
    Left,
    Right
}

// 一次 Lab 访问的排版、摆放实例与效果。完成、切换布局或离开时整体丢弃。
public sealed class LabSessionState
{
    private readonly HashSet<string> equipmentIds;
    private readonly LabItemInstance[] samples = new LabItemInstance[2];

    public LabSessionState(LabLayoutMode layout, IEnumerable<string> registeredEquipmentIds)
    {
        Layout = layout;
        equipmentIds = new HashSet<string>(registeredEquipmentIds, StringComparer.Ordinal);
        Samples = Array.AsReadOnly(samples);
    }

    public LabLayoutMode Layout { get; }
    public LabItemInstance Single { get; private set; }
    public LabItemInstance Equipment { get; private set; }
    public IReadOnlyList<LabItemInstance> Samples { get; }

    public bool CanComplete => Layout == LabLayoutMode.Single ? Single != null : Equipment != null;

    public LabItemInstance Get(LabSlotRole role) => role switch
    {
        LabSlotRole.Single => Single,
        LabSlotRole.Equipment => Equipment,
        LabSlotRole.Left => samples[0],
        LabSlotRole.Right => samples[1],
        _ => null
    };

    public bool CanPlace(LabSlotRole role, AlchemyItem item)
    {
        if (item == null || item.kind != BagKind.Facility)
            return false;

        return role switch
        {
            LabSlotRole.Single => Layout == LabLayoutMode.Single && Single == null,
            LabSlotRole.Equipment => Layout == LabLayoutMode.Triple && Equipment == null &&
                                     item.IsStandaloneFacility && equipmentIds.Contains(item.id),
            LabSlotRole.Left => CanPlaceSample(0, item),
            LabSlotRole.Right => CanPlaceSample(1, item),
            _ => false
        };
    }

    public bool TryPlace(LabSlotRole role, AlchemyItem item)
    {
        if (!CanPlace(role, item))
            return false;

        var instance = new LabItemInstance(item);
        switch (role)
        {
            case LabSlotRole.Single:
                Single = instance;
                break;
            case LabSlotRole.Equipment:
                Equipment = instance;
                break;
            case LabSlotRole.Left:
                samples[0] = instance;
                break;
            case LabSlotRole.Right:
                samples[1] = instance;
                break;
        }

        return true;
    }

    // 只判断能否产生实际变化；数量为 0、目标不符或已经满 100% 都返回 false。
    internal bool CanApplyLightness(LabSlotRole role, SpellBuffs buffs)
    {
        var target = Get(role);
        if (target == null || buffs == null)
            return false;

        return buffs.LightnessFor(target.Category) > 0m && target.Lightness < 1m;
    }

    internal bool TryApplyLightness(LabSlotRole role, SpellBuffs buffs)
    {
        var target = Get(role);
        return target != null && buffs != null &&
               target.TryApplyLightness(buffs.LightnessFor(target.Category));
    }

    internal ScaleComparisonResult EvaluateScale()
    {
        if (samples[0] == null && samples[1] == null)
            return ScaleComparisonResult.Empty;

        var left = samples[0]?.CurrentWeight ?? 0f;
        var right = samples[1]?.CurrentWeight ?? 0f;
        if (Mathf.Approximately(left, right))
            return ScaleComparisonResult.Balanced;

        return left > right ? ScaleComparisonResult.LeftHeavier : ScaleComparisonResult.RightHeavier;
    }

    internal void Reset()
    {
        Single = null;
        Equipment = null;
        Array.Clear(samples, 0, samples.Length);
    }

    private bool CanPlaceSample(int index, AlchemyItem item) =>
        Layout == LabLayoutMode.Triple && Equipment != null && samples[index] == null &&
        item.CanAttachToFacility(Equipment.Item.id);
}
