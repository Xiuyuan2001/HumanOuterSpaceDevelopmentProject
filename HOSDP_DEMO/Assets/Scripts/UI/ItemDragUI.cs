using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 拖拽物品卡片的 UI 组件
public sealed class ItemDragUI : MonoBehaviour
{
    [SerializeField] private ItemCardUI dragCardPrefab;
    [SerializeField] private ItemCardUI spellCardPrefab;

    private InventoryState state;
    private AlchemyPresentation presentation;
    private ItemCardUI dragCard;
    private ItemCardUI spellCard;
    private ItemCardUI activeCard;
    private RectTransform activeCardRect;
    private ItemSlot source;
    private InventoryEntry draggedEntry;
    private int? pointer;
    private RoomDragMode dragMode;

    internal void ValidateReferences()
    {
        if (dragCardPrefab == null)
            throw new InvalidOperationException("共享拖拽层缺少物品卡片预制体引用。");
    }

    internal void Initialize(InventoryState state, AlchemyPresentation presentation)
    {
        this.state = state;
        this.presentation = presentation;
        dragCard = CreateCard(dragCardPrefab, "Dragged Item");
        spellCard = spellCardPrefab != null ? CreateCard(spellCardPrefab, "Dragged Spell") : dragCard;
    }

    private ItemCardUI CreateCard(ItemCardUI prefab, string cardName)
    {
        var card = Instantiate(prefab, transform);
        card.name = cardName;
        var canvasGroup = card.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.92f;
        card.gameObject.SetActive(false);
        return card;
    }

    internal RoomDragMode Mode => dragMode;

    internal void SetDragMode(RoomDragMode mode) => dragMode = mode;

    // 返回 true 表示这次按下开始的是物品拖拽，false 表示这里没有可拖的物品
    internal bool Begin(ItemSlot slot, PointerEventData eventData, RoomDragMode mode = RoomDragMode.Workbench)
    {
        // hasValue 判断是否已经有拖拽的物品了，button 判断是否是鼠标左键点击
        if (dragMode != mode || pointer.HasValue || eventData.button != PointerEventData.InputButton.Left)
            return false;

        var entry = mode == RoomDragMode.LabFacility ? state.GetLabMovableItem(slot) : state.GetMovableItem(slot);
        if (entry == null)
            return false;

        source = slot;
        draggedEntry = entry;
        pointer = eventData.pointerId;
        activeCard = entry.Item.kind == BagKind.Spell ? spellCard : dragCard;
        activeCardRect = (RectTransform)activeCard.transform;
        RefreshPresentation();
        activeCard.gameObject.SetActive(true);
        UpdatePosition(eventData);
        return true;
    }

    internal void RefreshPresentation()
    {
        if (activeCard != null)
            activeCard.Display(draggedEntry, presentation);
    }

    // 拖拽过程中更新物品卡片（Dragged Item Prefab - ItemSlot Prefab）的位置
    internal void UpdatePosition(PointerEventData eventData)
    {
        if (!Owns(eventData))
            return;

        // 将鼠标位置转换为拖拽物品卡片的本地坐标
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, eventData.position, eventData.pressEventCamera, out var point);
        activeCardRect.anchoredPosition = point;
    }

    internal void DropOnSlot(ItemSlot target, PointerEventData eventData)
    {
        if (target.IsWorkbench)
        {
            if (dragMode == RoomDragMode.Workbench && Owns(eventData) && state.TryPlace(source, target.Index))
                Cancel();
        }
        else
        {
            DropOnBag(target.Bag, eventData);
        }
    }

    internal void DropOnBag(int bag, PointerEventData eventData)
    {
        if (dragMode == RoomDragMode.Workbench && Owns(eventData) && state.TryReturn(source, bag))
            Cancel();
    }

    // Lab 只接受来自实验设施背包的器材/样本和来自符咒背包的符咒。
    internal bool TryGetLabDrop(PointerEventData eventData, out ItemSlot address, out InventoryEntry entry)
    {
        address = source;
        entry = null;
        if (dragMode != RoomDragMode.LabFacility || !Owns(eventData) ||
            state.GetLabMovableItem(source) != draggedEntry)
            return false;

        entry = draggedEntry;
        return true;
    }

    internal void End(PointerEventData eventData)
    {
        if (Owns(eventData))
            Cancel();
    }

    internal void Cancel()
    {
        pointer = null;
        draggedEntry = null;
        activeCard = null;
        activeCardRect = null;
        if (dragCard != null)
            dragCard.gameObject.SetActive(false);
        if (spellCard != null && spellCard != dragCard)
            spellCard.gameObject.SetActive(false);
    }

    private bool Owns(PointerEventData eventData) => pointer == eventData.pointerId;

    private void OnDisable() => Cancel();
}
