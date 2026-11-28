using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class SlotPanelUI : UIBase
{
    private readonly List<Action> refreshers = new List<Action>();
    private InventoryState state;

    protected ItemDragUI Drag { get; private set; }
    private protected AlchemyPresentation Presentation { get; private set; }
    private protected bool HasWorkbenchItems => state.HasWorkbenchItems;

    internal void Build(
        AlchemyDemoConfig config, InventoryState state, ItemDragUI drag,
        Func<GameObject, Transform, GameObject> spawn, AlchemyPresentation presentation = null)
    {
        this.state = state;
        Drag = drag;
        Presentation = presentation ?? new AlchemyPresentation(config, new AlchemyKnowledge());
        refreshers.Clear();
        BuildLayout(config, spawn);
        Refresh();
    }

    protected abstract void BuildLayout(AlchemyDemoConfig config, Func<GameObject, Transform, GameObject> spawn);

    internal void Refresh()
    {
        RebuildSlots();
        RefreshPresentation();
    }

    internal void RefreshPresentation()
    {
        foreach (var refresh in refreshers)
            refresh();
    }

    // 库存变化后重新同步卡片数量和绑定；默认只刷新显示
    private protected virtual void RebuildSlots() { }

    private protected void ResetRefreshers() => refreshers.Clear();

    // 登记卡片刷新，Refresh 时重新读取库存
    private protected void TrackRefresh(Action refresh) => refreshers.Add(refresh);

    private protected InventoryEntry GetItem(ItemSlot slot) => state.GetItem(slot);

    private protected List<int> GetOccupiedSlots(int bag) => state.GetOccupiedSlots(bag);

    private protected void BuildSlots(
        Transform root, Component prefab, int count, Func<GameObject, Transform, GameObject> spawn,
        Func<int, ItemSlot> addressAt, Action<Transform, int> labelSlot, Action<Transform, ItemSlot> bindSlot)
    {
        EnsureChildren(root, prefab, count, spawn);
        for (var i = 0; i < count; i++)
        {
            var child = root.GetChild(i);
            labelSlot(child, i);
            bindSlot(child, addressAt(i));
        }
    }

    private protected void BindItemSlot(Transform card, ItemSlot address) => BindItemSlot(card, address, null);

    private protected void BindItemSlot(
        Transform card, ItemSlot address, Action<ItemSlotUI, string> editGuess)
    {
        var view = card.GetComponentInChildren<ItemSlotUI>(true);
        view.Bind(Drag, address, editGuess);
        TrackRefresh(() => view.Display(GetItem(address), Presentation));
    }

    private protected void BindFacilitySlot(Transform card, ItemSlot address)
    {
        var view = card.GetComponentInChildren<FacilitySlotUI>(true);
        view.Bind(Drag, address);
        TrackRefresh(() => view.Display(GetItem(address)));
    }

    protected static void EnsureChildren(
        Transform root, Component prefab, int count, Func<GameObject, Transform, GameObject> spawn)
    {
        while (root.childCount < count)
            spawn(prefab.gameObject, root);

        for (var i = 0; i < root.childCount; i++)
            root.GetChild(i).gameObject.SetActive(i < count);
    }

    protected virtual void OnDisable() => Drag?.Cancel();
}
