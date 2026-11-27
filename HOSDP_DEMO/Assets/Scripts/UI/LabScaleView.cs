using System;

public sealed class LabScaleView : LabEquipmentView
{
    internal override string Evaluate(LabSessionState state)
    {
        var result = state.EvaluateScale() switch
        {
            ScaleComparisonResult.Empty => "两侧为空",
            ScaleComparisonResult.LeftHeavier => "左侧更重",
            ScaleComparisonResult.RightHeavier => "右侧更重",
            _ => "两侧平衡"
        };
        return $"判定：{result}";
    }
}
