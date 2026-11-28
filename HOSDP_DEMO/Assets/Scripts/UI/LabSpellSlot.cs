using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LabSpellSlot : MonoBehaviour, IDropHandler
{
    [SerializeField] private LabDropTarget target;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button clearButton;

    private static readonly Color Available = new Color(0.92f, 0.99f, 0.98f, 1f);
    private static readonly Color Locked = new Color(0.8f, 0.86f, 0.89f, 0.68f);
    private static readonly Color Occupied = new Color(0.67f, 0.94f, 0.9f, 1f);
    private LabUI lab;

    internal LabSlotRole Initialize(LabUI room)
    {
        if (target == null || frame == null || !frame.raycastTarget || icon == null ||
            label == null || clearButton == null)
            throw new InvalidOperationException($"{name} 缺少符咒框的目标、图标或清除按钮。");

        lab = room;
        clearButton.onClick.AddListener(() => lab.ClearSpell(target.Role));
        return target.Role;
    }

    internal void Display(LabSessionState state, AlchemyPresentation presentation)
    {
        var pending = state.PendingSpell;
        var spell = pending?.Target == target.Role ? pending.Value.Entry.Item : null;
        var available = state.CanQueueSpell(target.Role);
        frame.color = spell != null ? Occupied : available ? Available : Locked;
        icon.sprite = spell == null ? null : presentation.SpellIcon(spell);
        icon.gameObject.SetActive(icon.sprite != null);
        label.text = spell == null ? "符咒" : icon.sprite == null ? presentation.SpellName(spell) : string.Empty;
        clearButton.gameObject.SetActive(spell != null);
    }

    public void OnDrop(PointerEventData eventData) => lab.DropSpell(target.Role, eventData);
}
