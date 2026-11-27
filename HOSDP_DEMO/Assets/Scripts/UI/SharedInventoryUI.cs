using System;
using UnityEngine;

[RequireComponent(typeof(UIManager))]
public sealed class SharedInventoryUI : MonoBehaviour
{
    [SerializeField] private AlchemySession session;
    [SerializeField] private InventoryUI inventory;
    [SerializeField] private ItemDragUI drag;

    internal AlchemySession Session => session;
    internal ItemDragUI Drag => drag;

    internal void Initialize()
    {
        if (session == null || session.Config == null || inventory == null || drag == null)
            throw new InvalidOperationException("Persistent 缺少会话配置、背包面板或拖拽层引用。");

        inventory.ValidateReferences();
        drag.ValidateReferences();
        session.Initialize();
        drag.Initialize(session.Inventory);
        inventory.Build(session.Config, session.Inventory, drag, (prefab, parent) => Instantiate(prefab, parent));
        session.Inventory.Changed += inventory.Refresh;
        GetComponent<UIManager>().Hide(inventory);
    }

    internal void Enter(RoomUI room)
    {
        ((RectTransform)inventory.transform).anchoredPosition = room.InventoryPosition;
        drag.SetDragMode(room.DragMode);
        inventory.Open(room.DefaultBag);
        GetComponent<UIManager>().Show(inventory);
    }

    private void OnDestroy()
    {
        if (session != null && session.Inventory != null && inventory != null)
            session.Inventory.Changed -= inventory.Refresh;
    }

#if UNITY_EDITOR
    public void BuildPreview(Func<GameObject, Transform, GameObject> spawn) =>
        inventory.Build(session.Config, new InventoryState(session.Config), null, spawn);
#endif
}
