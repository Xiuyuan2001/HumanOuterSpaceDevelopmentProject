using System;
using UnityEngine;

public enum SpellBuffType
{
    [InspectorName("变轻")]
    Lightness
}

[Flags]
public enum LabBuffTarget
{
    [InspectorName("器材")]
    Equipment = 1,
    [InspectorName("样本")]
    Sample = 2,
    [InspectorName("器材与样本")]
    Both = Equipment | Sample
}

// 一条件性 Buff 规则：工作台某个槽位里的某种字段，每实际消耗一份贡献多少减重。
[Serializable]
public sealed class SpellBuffRule
{
    [Tooltip("工作台槽位 ID，必须与 workbench 中的 id 一致")]
    public string slotId;

    [Tooltip("字段物品 ID，必须存在于 items 目录")]
    public string fieldItemId;

    [Tooltip("当前只支持变轻")]
    public SpellBuffType type = SpellBuffType.Lightness;

    [Range(0f, 1f), Tooltip("每实际消耗一份字段贡献的减重比例。0.25 表示减重 25%。")]
    public float amountPerUnit;

    [Tooltip("这条效果可以作用的目标类别")]
    public LabBuffTarget target = LabBuffTarget.Both;
}
