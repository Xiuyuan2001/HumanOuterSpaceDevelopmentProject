using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LabUI : RoomUI
{
    [SerializeField] private LabStatusUI status;
    [SerializeField] private TMP_Text facilityHeading;
    [SerializeField] private HoldButton completeButton;
    [SerializeField] private Button leftArrowButton;
    [SerializeField] private Button rightArrowButton;
    [SerializeField] private GameObject singleLayout;
    [SerializeField] private GameObject tripleLayout;
    [SerializeField] private LabDropTarget singleTarget;
    [SerializeField] private LabDropTarget equipmentTarget;
    [SerializeField] private LabDropTarget leftTarget;
    [SerializeField] private LabDropTarget rightTarget;
    [SerializeField] private LabSpellSlot[] spellSlots;
    [SerializeField] private LabEquipmentView[] equipmentViews;

    private LabSessionState labState;
    private InventoryState inventory;
    private ItemDragUI drag;
    private AlchemyPresentation presentation;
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
        presentation = session.Presentation;
        status.ValidateReferences();
        status.Initialize(presentation);
        facilityHeading.text = "实验设施";
        singleTarget.Initialize(this);
        equipmentTarget.Initialize(this);
        leftTarget.Initialize(this);
        rightTarget.Initialize(this);
        completeButton.ValidateReferences();
        if (spellSlots == null || spellSlots.Length != 4)
            throw new InvalidOperationException("Lab 必须为单框和三框绑定四个符咒框。");

        var spellRoles = new HashSet<LabSlotRole>();
        foreach (var slot in spellSlots)
            if (slot == null || !spellRoles.Add(slot.Initialize(this)))
                throw new InvalidOperationException("Lab 的符咒框必须各自对应一个不同的物品框。");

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
        completeButton.Completed += CompleteExperiment;
        leftArrowButton.interactable = true;
        rightArrowButton.interactable = true;
        OpenLayout(0);
        status.ResetVisit();
        presentation.Knowledge.Changed += RefreshPresentation;
    }

    internal void DropFacility(LabSlotRole role, PointerEventData eventData)
    {
        if (!drag.TryGetLabDrop(eventData, out var source, out var entry))
            return;

        if (!labState.CanPlace(role, entry.Item))
            return;

        if (!entry.Item.unlimited && !inventory.TryTakeFacility(source, entry))
            return;

        labState.TryPlace(role, entry.Item);
        drag.Cancel();
        Refresh();
        status.ReportOperation($"放置了一个『{entry.Item.name}』");
    }

    internal void DropSpell(LabSlotRole role, PointerEventData eventData)
    {
        if (!drag.TryGetLabDrop(eventData, out var source, out var entry) ||
            !labState.TryQueueSpell(role, source, entry))
            return;

        drag.Cancel();
        Refresh();
    }

    internal void ClearSpell(LabSlotRole role)
    {
        if (labState.ClearSpell(role))
            Refresh();
    }

    private void ApplyPendingSpell(PendingLabSpell pending)
    {
        var target = labState.Get(pending.Target);
        var spell = pending.Entry;
        var beforeWeight = target.CurrentWeight;
        var beforeLightness = target.Lightness;
        if (inventory.GetLabMovableItem(pending.Source) != spell ||
            !target.TryApplyLightness(spell.Item.id, spell.Buffs.Lightness))
        {
            status.ReportSpell(spell.Item, target.Item, beforeWeight, beforeWeight, 0m);
            return;
        }

        inventory.SpendSpell(pending.Source, spell);
        status.ReportSpell(spell.Item, target.Item, beforeWeight, target.CurrentWeight,
            target.Lightness - beforeLightness);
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
        var spellTarget = labState.PendingSpell?.Target;
        singleTarget.Display(labState.Single, "拖入实验物品", spellTarget == LabSlotRole.Single);
        equipmentTarget.Display(labState.Equipment, "拖入器材", spellTarget == LabSlotRole.Equipment);

        var sampleHint = labState.Equipment != null ? "拖入样本" : "先放置器材";
        leftTarget.Display(labState.Get(LabSlotRole.Left), sampleHint, spellTarget == LabSlotRole.Left);
        rightTarget.Display(labState.Get(LabSlotRole.Right), sampleHint, spellTarget == LabSlotRole.Right);
        RefreshSpellSlots();

        foreach (var view in equipmentViews)
            view.Present(labState.Equipment != null && view.FacilityId == labState.Equipment.Item.id);

        completeButton.interactable = labState.CanComplete;
        facilityHeading.text = "实验设施";
    }

    private void CompleteExperiment()
    {
        if (!labState.CanComplete)
            return;

        drag.Cancel();
        if (labState.PendingSpell is PendingLabSpell pending)
            ApplyPendingSpell(pending);

        if (labState.Layout == LabLayoutMode.Single)
            status.ReportOperation($"单框实验：放入『{labState.Single.Item.name}』");
        else
            status.ReportOperation(FindEquipment(labState.Equipment.Item.id).Evaluate(labState));

        ResetLab();
    }

    internal override void Leave()
    {
        drag.Cancel();
        ResetLab();
    }

    private void ResetLab()
    {
        completeButton.CancelHold();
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

    private void RefreshPresentation()
    {
        RefreshSpellSlots();
        status.RefreshPresentation();
    }

    private void RefreshSpellSlots()
    {
        foreach (var slot in spellSlots)
            slot.Display(labState, presentation);
    }

    private void OnDestroy()
    {
        if (presentation != null)
            presentation.Knowledge.Changed -= RefreshPresentation;
    }
}
