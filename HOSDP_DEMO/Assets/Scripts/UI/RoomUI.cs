using System;
using UnityEngine;
using UnityEngine.UI;

public enum AlchemyRoom
{
    Table,
    Lab
}

internal enum RoomDragMode
{
    None,
    Workbench,
    LabFacility
}

[RequireComponent(typeof(UIManager), typeof(Canvas))]
public abstract class RoomUI : UIBase
{
    [SerializeField] private Button navigationButton;
    [SerializeField] private Vector2 inventoryPosition;

    internal Vector2 InventoryPosition => inventoryPosition;
    internal abstract BagKind DefaultBag { get; }
    internal virtual RoomDragMode DragMode => RoomDragMode.None;
    protected abstract AlchemyRoom Destination { get; }

    // Keep the canvas visible for scene editing and hide it before the first runtime frame.
    private void Awake() => SetVisible(false);

    internal void Prepare(SceneLoader loader, AlchemySession session, ItemDragUI drag)
    {
        if (navigationButton == null || navigationButton.targetGraphic == null)
            throw new InvalidOperationException($"{gameObject.scene.name} 缺少可交互的房间导航按钮。");

        PrepareRoom(session, drag);
        navigationButton.onClick.AddListener(() => loader.Request(Destination));
    }

    protected abstract void PrepareRoom(AlchemySession session, ItemDragUI drag);

    internal virtual void Leave() { }

    internal void Present(bool visible)
    {
        var ui = GetComponent<UIManager>();
        if (visible)
            ui.Show(this);
        else
            ui.Hide(this);
    }
}
