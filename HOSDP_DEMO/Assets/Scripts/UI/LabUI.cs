using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LabUI : RoomUI
{
    [SerializeField] private LabStatusUI status;
    [SerializeField] private TMP_Text facilityHeading;
    [SerializeField] private Button completeButton;
    [SerializeField] private Button leftArrowButton;
    [SerializeField] private Button rightArrowButton;
    [SerializeField] private GameObject singleLayout;
    [SerializeField] private GameObject tripleLayout;
    [SerializeField] private LabDropTarget singleTarget;
    [SerializeField] private LabDropTarget equipmentTarget;
    [SerializeField] private LabDropTarget leftTarget;
    [SerializeField] private LabDropTarget rightTarget;
    [SerializeField] private LabEquipmentView[] equipmentViews;

    private LabSessionState labState;
    private InventoryState inventory;
    private ItemDragUI drag;
    private int layoutIndex;

    internal override BagKind DefaultBag => BagKind.Facility;
    internal override RoomDragMode DragMode => RoomDragMode.LabFacility;
    protected override AlchemyRoom Destination => AlchemyRoom.Table;

    protected override void PrepareRoom(AlchemySession session, ItemDragUI drag)
    {
        if (status == null || facilityHeading == null || completeButton == null ||
            leftArrowButton == null || rightArrowButton == null || singleLayout == null ||
            tripleLayout == null || singleTarget == null || equipmentTarget == null ||
            leftTarget == null || rightTarget == null || equipmentViews == null ||
            equipmentViews.Length == 0)
            throw new InvalidOperationException("Lab 缺少操作记录、布局、投放框、切换按钮或器材注册引用。");

        if (singleTarget.Role != LabSlotRole.Single || equipmentTarget.Role != LabSlotRole.Equipment ||
            leftTarget.Role != LabSlotRole.Left || rightTarget.Role != LabSlotRole.Right)
            throw new InvalidOperationException("Lab 投放框的槽位角色与场景装配不一致。");

        inventory = session.Inventory;
        this.drag = drag;
        status.ValidateReferences();
        facilityHeading.text = "实验设施";
        singleTarget.Initialize(this);
        equipmentTarget.Initialize(this);
        leftTarget.Initialize(this);
        rightTarget.Initialize(this);

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var view in equipmentViews)
        {
            if (view == null || !inventory.IsStandaloneFacility(view.FacilityId) || !ids.Add(view.FacilityId))
                throw new InvalidOperationException("Lab 器材视图必须绑定目录中不同的独立器材 ID。");

            view.Initialize();
        }

        foreach (var item in session.Config.items)
        {
            if (item?.kind != BagKind.Facility)
                continue;

            foreach (var hostId in item.HostFacilityIds)
                if (!ids.Contains(hostId))
                    throw new InvalidOperationException($"实验物品『{item.id}』的宿主『{hostId}』缺少 Lab 器材注册。");
        }

        leftArrowButton.onClick.AddListener(() => CycleLayout(-1));
        rightArrowButton.onClick.AddListener(() => CycleLayout(1));
        completeButton.onClick.AddListener(OnCompleteClicked);
        leftArrowButton.interactable = true;
        rightArrowButton.interactable = true;
        OpenLayout(0);
        status.ResetVisit();
    }

    internal void Drop(LabSlotRole role, PointerEventData eventData)
    {
        if (!drag.TryGetLabDrop(eventData, out var source, out var entry))
            return;

        if (entry.Item.kind == BagKind.Spell)
            TryCast(role, source, entry);
        else if (entry.Item.kind == BagKind.Facility)
            TryPlace(role, source, entry);
    }

    private void TryPlace(LabSlotRole role, ItemSlot source, InventoryEntry entry)
    {
        if (!labState.CanPlace(role, entry.Item))
            return;

        if (!entry.Item.unlimited && !inventory.TryTakeFacility(source, entry))
            return;

        labState.TryPlace(role, entry.Item);
        drag.Cancel();
        Refresh();
        status.ReportOperation($"放置了一个『{entry.Item.name}』");
    }

    private void TryCast(LabSlotRole role, ItemSlot source, InventoryEntry entry)
    {
        var target = labState.Get(role);
        if (target == null || !labState.CanApplyLightness(role, entry.Buffs) ||
            !inventory.CanSpendSpell(source, entry))
            return;

        var before = target.Lightness;
        if (!labState.TryApplyLightness(role, entry.Buffs) ||
            !inventory.TrySpendSpell(source, entry))
            return;

        drag.Cancel();
        Refresh();
        var applied = target.Lightness - before;
        status.ReportOperation(
            $"对『{target.Item.name}』施放『{entry.Item.name}』：减重 {FormatPercent(applied)}，" +
            $"当前重量 {FormatWeight(target.CurrentWeight)}");
    }

    private void CycleLayout(int direction)
    {
        drag.Cancel();
        ResetLab();
        OpenLayout((layoutIndex + direction + 2) % 2);
    }

    private void OpenLayout(int index)
    {
        layoutIndex = index;
        var mode = index == 0 ? LabLayoutMode.Single : LabLayoutMode.Triple;
        singleLayout.SetActive(mode == LabLayoutMode.Single);
        tripleLayout.SetActive(mode == LabLayoutMode.Triple);

        var ids = new string[equipmentViews.Length];
        for (var i = 0; i < equipmentViews.Length; i++)
            ids[i] = equipmentViews[i].FacilityId;

        labState = new LabSessionState(mode, ids);
        Refresh();
    }

    private void Refresh()
    {
        singleTarget.Display(labState.Single, "拖入实验物品");
        equipmentTarget.Display(labState.Equipment, "拖入器材");

        var sampleHint = labState.Equipment != null ? "拖入样本" : "先放置器材";
        leftTarget.Display(labState.Get(LabSlotRole.Left), sampleHint);
        rightTarget.Display(labState.Get(LabSlotRole.Right), sampleHint);

        foreach (var view in equipmentViews)
            view.Present(labState.Equipment != null && view.FacilityId == labState.Equipment.Item.id);

        completeButton.interactable = labState.CanComplete;
        facilityHeading.text = "实验设施";
    }

    private void OnCompleteClicked()
    {
        drag.Cancel();
        if (layoutIndex == 0)
        {
            if (labState.Single == null)
                return;

            status.ReportOperation($"单框实验：放入『{labState.Single.Item.name}』");
        }
        else
        {
            if (labState.Equipment == null)
                return;

            status.ReportOperation(FindEquipment(labState.Equipment.Item.id).Evaluate(labState));
        }

        ResetLab();
    }

    internal override void Leave()
    {
        drag.Cancel();
        ResetLab();
    }

    private void ResetLab()
    {
        labState.Reset();
        foreach (var view in equipmentViews)
            view.Present(false);
        inventory.ReturnLabItems();
        Refresh();
    }

    private LabEquipmentView FindEquipment(string itemId)
    {
        foreach (var view in equipmentViews)
            if (view.FacilityId == itemId)
                return view;

        throw new InvalidOperationException($"已完成判定但找不到器材『{itemId}』的视图。");
    }

    private static string FormatPercent(decimal value) =>
        (value * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    private static string FormatWeight(float value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
