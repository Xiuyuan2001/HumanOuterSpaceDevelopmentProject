using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ItemSlotUI : ItemCardUI, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    private ItemDragUI drag;
    private ItemSlot address;
    private ScrollRect scroll;
    private bool scrolling;

    internal void Bind(ItemDragUI drag, ItemSlot address)
    {
        this.drag = drag;
        this.address = address;
    }

    // 拖不起物品时（空格子、不允许放入合成台的背包），把拖拽交给外层滚动列表
    public void OnBeginDrag(PointerEventData eventData)
    {
        scrolling = !drag.Begin(address, eventData, drag.Mode) && Scroll != null && Scroll.content != null;
        if (scrolling)
            Scroll.OnBeginDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (scrolling)
            Scroll.OnDrag(eventData);
        else
            drag.UpdatePosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (scrolling)
        {
            scrolling = false;
            Scroll.OnEndDrag(eventData);
            return;
        }

        drag.End(eventData);
    }

    public void OnDrop(PointerEventData eventData) => drag.DropOnSlot(address, eventData);

    private ScrollRect Scroll
    {
        get
        {
            if (scroll == null)
                scroll = GetComponentInParent<ScrollRect>();
            return scroll;
        }
    }
}
