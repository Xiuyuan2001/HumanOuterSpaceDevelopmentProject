using System;
using TMPro;
using UnityEngine;

public sealed class WorkbenchUI : SlotPanelUI
{
    [SerializeField] private RectTransform rowsRoot;
    [SerializeField] private RectTransform rowPrefab;
    [SerializeField] private HoldButton smeltButton;
    [SerializeField] private TMP_Text smeltStatus;

    private SmeltingService smelting;
    private SmeltingResult? lastResult;
    private AlchemyItem lastOutput;

    internal void ValidateReferences()
    {
        if (rowsRoot == null || rowPrefab == null || smeltButton == null || smeltStatus == null)
            throw new InvalidOperationException("工作台缺少槽位预制体、熔炼按钮或结果文本引用。");

        smeltButton.ValidateReferences();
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
        TrackRefresh(RefreshControls);
    }

    internal void InitializeSmelting(SmeltingService service)
    {
        smelting = service;
        smeltButton.Completed += Smelt;
    }

    private void Smelt()
    {
        Drag.Cancel();
        lastResult = smelting.Smelt(out lastOutput);
        RefreshControls();
    }

    private void RefreshControls()
    {
        smeltButton.interactable = HasWorkbenchItems;
        if (!smeltButton.interactable)
            smeltButton.CancelHold();

        smeltStatus.text = lastResult switch
        {
            null => string.Empty,
            SmeltingResult.Stored => $"已放入符咒背包：{Presentation.SpellName(lastOutput)}",
            SmeltingResult.Empty => "请先放入材料",
            _ => "符咒无法入包，材料已保留"
        };
    }

    private void OnDestroy()
    {
        if (smelting != null)
            smeltButton.Completed -= Smelt;
    }
}
