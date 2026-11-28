using System;
using UnityEngine;

public sealed class AlchemyUI : RoomUI
{
    [SerializeField] private WorkbenchUI workbench;
    [SerializeField] private AlchemyDemoConfig previewConfig;

    private InventoryState inventory;
    private AlchemyKnowledge knowledge;

    internal override BagKind DefaultBag => BagKind.Field;
    internal override RoomDragMode DragMode => RoomDragMode.Workbench;
    protected override AlchemyRoom Destination => AlchemyRoom.Lab;

    protected override void PrepareRoom(AlchemySession session, ItemDragUI drag)
    {
        if (workbench == null)
            throw new InvalidOperationException("Table 缺少 WorkbenchUI 引用。");

        workbench.ValidateReferences();
        workbench.Build(session.Config, session.Inventory, drag, (prefab, parent) => Instantiate(prefab, parent),
            session.Presentation);
        workbench.InitializeSmelting(new SmeltingService(session.Config, session.Inventory));
        inventory = session.Inventory;
        knowledge = session.Presentation.Knowledge;
        inventory.Changed += workbench.Refresh;
        knowledge.Changed += workbench.RefreshPresentation;
    }

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.Changed -= workbench.Refresh;
        if (knowledge != null)
            knowledge.Changed -= workbench.RefreshPresentation;
    }

#if UNITY_EDITOR
    public void BuildPreview(Func<GameObject, Transform, GameObject> spawn) =>
        workbench.Build(previewConfig, new InventoryState(previewConfig), null, spawn);
#endif
}
