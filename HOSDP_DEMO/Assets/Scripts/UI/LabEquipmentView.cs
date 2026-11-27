using System;
using UnityEngine;

// 三框中间器材的注册项：ID 决定准入，body 决定主体呈现，Evaluate 决定完成判定。
public abstract class LabEquipmentView : MonoBehaviour
{
    [SerializeField] private string facilityId;
    [SerializeField] private string stageName;
    [SerializeField] private GameObject body;

    internal string FacilityId => facilityId;
    internal string StageName => stageName;

    internal void Initialize()
    {
        if (string.IsNullOrWhiteSpace(facilityId) || string.IsNullOrWhiteSpace(stageName) || body == null)
            throw new InvalidOperationException($"实验器材视图『{name}』缺少 ID、标题或主体引用。");

        body.SetActive(false);
    }

    internal void Present(bool visible) => body.SetActive(visible);
    internal abstract string Evaluate(LabSessionState state);
}
