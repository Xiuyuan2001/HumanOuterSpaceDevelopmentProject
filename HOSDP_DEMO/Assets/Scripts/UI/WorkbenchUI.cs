using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WorkbenchUI : SlotPanelUI
{
    [SerializeField] private RectTransform rowsRoot;
    [SerializeField] private RectTransform rowPrefab;
    [SerializeField] private Button smeltButton;            // 合成 btn - TODO： 长按合成 （进度条动画感觉可以用slider实现）
    [SerializeField] private TMP_Text smeltStatus;

    private SmeltingService smelting;

    internal void ValidateReferences()
    {
        if (rowsRoot == null || rowPrefab == null || smeltButton == null || smeltStatus == null)
            throw new InvalidOperationException("工作台缺少槽位预制体、熔炼按钮或结果文本引用。");
    }

    protected override void BuildLayout(AlchemyDemoConfig config, Func<GameObject, Transform, GameObject> spawn)
    {
        var slots = config.GetWorkbenchSlots();
        BuildSlots(rowsRoot, rowPrefab, slots.Count, spawn, ItemSlot.OnWorkbench, (row, index) =>
        {
            var label = slots[index].label;
            row.name = $"{index + 1:D2} {label}";
            row.GetComponent<TMP_Text>().text = label;
        }, BindItemSlot);
    }

    internal void InitializeSmelting(SmeltingService service)
    {
        smelting = service;
        smeltButton.onClick.AddListener(Smelt);
    }

    private void Smelt()
    {
        Drag.Cancel();
        var result = smelting.Smelt(out var output);
        smeltStatus.text = result switch
        {
            SmeltingResult.Stored => $"已入符咒背包  {output.name}",
            SmeltingResult.Empty => "请先放入材料",
            _ => "符咒无法入包，材料已保留"
        };
    }

    private void OnDestroy() => smeltButton.onClick.RemoveListener(Smelt);
}
