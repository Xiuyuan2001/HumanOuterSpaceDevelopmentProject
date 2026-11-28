using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(UIManager))]
public sealed class SharedInventoryUI : MonoBehaviour
{
    [SerializeField] private AlchemySession session;
    [SerializeField] private InventoryUI inventory;
    [SerializeField] private ItemDragUI drag;
    [SerializeField] private Button developerModeButton;
    [SerializeField] private TMP_Text developerModeLabel;

    internal AlchemySession Session => session;
    internal ItemDragUI Drag => drag;

    internal void Initialize()
    {
        if (session == null || session.Config == null || inventory == null || drag == null ||
            developerModeButton == null || developerModeLabel == null)
            throw new InvalidOperationException("Persistent 缺少会话配置、背包面板、拖拽层或开发者模式按钮引用。");

        inventory.ValidateReferences();
        drag.ValidateReferences();
        session.Initialize();
        drag.Initialize(session.Inventory, session.Presentation);
        inventory.Build(session.Config, session.Inventory, drag, (prefab, parent) => Instantiate(prefab, parent),
            session.Presentation);
        session.Inventory.Changed += inventory.Refresh;
        var knowledge = session.Presentation.Knowledge;
        knowledge.Changed += RefreshPresentation;
        developerModeButton.onClick.AddListener(knowledge.ToggleDeveloperMode);
        RefreshPresentation();
        GetComponent<UIManager>().Hide(inventory);
    }

    private void RefreshPresentation()
    {
        var enabled = session.Presentation.Knowledge.DeveloperMode;
        developerModeLabel.text = enabled ? "开发者模式 · 开" : "开发者模式 · 关";
        developerModeButton.image.color = enabled ? new Color32(179, 232, 226, 255) :
            new Color32(228, 234, 242, 255);
        inventory.RefreshPresentation();
        drag.RefreshPresentation();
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
        {
            session.Inventory.Changed -= inventory.Refresh;
            var knowledge = session.Presentation.Knowledge;
            knowledge.Changed -= RefreshPresentation;
            developerModeButton.onClick.RemoveListener(knowledge.ToggleDeveloperMode);
        }
    }

#if UNITY_EDITOR
    public void BuildPreview(Func<GameObject, Transform, GameObject> spawn) =>
        inventory.Build(session.Config, new InventoryState(session.Config), null, spawn);
#endif
}
