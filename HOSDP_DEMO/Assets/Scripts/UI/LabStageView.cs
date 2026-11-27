using System.Collections.Generic;

// 水池、水槽按照样本配置记录浮沉结果。
public sealed class LabStageView : LabEquipmentView
{
    internal override string Evaluate(LabSessionState state)
    {
        var results = new List<string>();
        foreach (var instance in state.Samples)
        {
            if (instance == null)
                continue;

            var result = instance.Item.waterResponse switch
            {
                WaterResponse.Floats => "浮起",
                WaterResponse.Sinks => "下沉",
                _ => "未设定浮沉结果"
            };
            results.Add($"『{instance.Item.name}』{result}");
        }

        var observation = results.Count > 0 ? string.Join("，", results) : "没有放入样本";
        return $"{StageName}实验：{observation}";
    }
}
