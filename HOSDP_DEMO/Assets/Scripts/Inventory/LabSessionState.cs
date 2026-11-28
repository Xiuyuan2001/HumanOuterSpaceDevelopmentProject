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

internal readonly struct PendingLabSpell
{
    internal PendingLabSpell(LabSlotRole target, ItemSlot source, InventoryEntry entry)
    {
        Target = target;
        Source = source;
        Entry = entry;
    }

    internal LabSlotRole Target { get; }
    internal ItemSlot Source { get; }
    internal InventoryEntry Entry { get; }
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
    internal PendingLabSpell? PendingSpell { get; private set; }

    public bool CanComplete => Layout == LabLayoutMode.Single ? Single != null : Equipment != null;

    public LabItemInstance Get(LabSlotRole role) => role switch
    {
        LabSlotRole.Single => Single,
        LabSlotRole.Equipment => Equipment,
        LabSlotRole.Left => samples[0],
        LabSlotRole.Right => samples[1],
        _ => null
    };

    internal bool CanQueueSpell(LabSlotRole role) => !PendingSpell.HasValue && Get(role) != null;

    internal bool TryQueueSpell(LabSlotRole role, ItemSlot source, InventoryEntry entry)
    {
        if (entry.Item.kind != BagKind.Spell || !CanQueueSpell(role))
            return false;

        PendingSpell = new PendingLabSpell(role, source, entry);
        return true;
    }

    internal bool ClearSpell(LabSlotRole role)
    {
        if (PendingSpell?.Target != role)
            return false;

        PendingSpell = null;
        return true;
    }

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
        PendingSpell = null;
        Array.Clear(samples, 0, samples.Length);
    }

    private bool CanPlaceSample(int index, AlchemyItem item) =>
        Layout == LabLayoutMode.Triple && Equipment != null && samples[index] == null &&
        item.CanAttachToFacility(Equipment.Item.id);
}
