using System;
using UnityEngine;

public enum SpellBuffType
{
    [InspectorName("变轻")]
    Lightness
}

public enum LabBuffTarget
{
    [InspectorName("实验设施")]
    Facility
}

[Serializable]
public sealed class SpellBuffDefinition
{
    public SpellBuffType type = SpellBuffType.Lightness;
    public LabBuffTarget target = LabBuffTarget.Facility;

    [Range(0f, 1f), Tooltip("减重比例。0.25 表示减重 25%。")]
    public float amount;
}
