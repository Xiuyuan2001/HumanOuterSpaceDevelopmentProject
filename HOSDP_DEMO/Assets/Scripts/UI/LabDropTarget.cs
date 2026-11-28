using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Lab 的单个投放框：只负责呈现与把 Drop 转给 LabUI，占用和准入由 LabSessionState 判定。
public sealed class LabDropTarget : MonoBehaviour, IDropHandler
{
    [SerializeField] private LabSlotRole role;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text detail;

    private LabUI lab;
    private Color frameColor;

    internal LabSlotRole Role => role;

    internal void Initialize(LabUI room)
    {
        if (frame == null || !frame.raycastTarget || icon == null || label == null || detail == null)
            throw new InvalidOperationException($"Lab 投放框『{role}』缺少可接收拖放的边框、图标或文本引用。");

        lab = room;
        frameColor = frame.color;
        Display(null, string.Empty);
    }

    internal void Display(LabItemInstance instance, string emptyHint, bool spellQueued = false)
    {
        var occupied = instance != null;
        frame.color = occupied ? frameColor : new Color(frameColor.r, frameColor.g, frameColor.b, frameColor.a * 0.85f);
        if (spellQueued)
            frame.color = new Color(0.58f, 0.94f, 0.9f, 1f);
        icon.gameObject.SetActive(occupied && instance.Item.icon != null);
        if (occupied && instance.Item.icon != null)
            icon.sprite = instance.Item.icon;

        label.text = occupied ? instance.Item.name : emptyHint;
        detail.text = occupied ? Describe(instance) : string.Empty;
    }

    private static string Describe(LabItemInstance instance)
    {
        if (instance.BaseWeight <= 0f)
            return string.Empty;

        return instance.Lightness > 0m
            ? $"当前重量 {Format(instance.CurrentWeight)}（减重 {FormatPercent(instance.Lightness)}）"
            : $"重量 {Format(instance.BaseWeight)}";
    }

    private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    private static string FormatPercent(decimal value) =>
        (value * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    public void OnDrop(PointerEventData eventData) => lab.DropFacility(role, eventData);
}
