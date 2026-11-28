using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LabStatusUI : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private TMP_Text messageText;

    private readonly List<(string Text, SpellObservation? Spell)> messages = new();
    private AlchemyPresentation presentation;

    internal void Initialize(AlchemyPresentation itemPresentation) => presentation = itemPresentation;

    internal void ValidateReferences()
    {
        if (scroll == null || scroll.content == null || messageText == null)
            throw new InvalidOperationException("Lab 状态窗口缺少滚动区域或文本引用。");
    }

    internal void ResetVisit()
    {
        messages.Clear();
        messageText.text = "暂无操作";
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
    }

    /// <summary>Records a completed operation for the current Lab visit.</summary>
    public void ReportOperation(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        messages.Add((message, null));
        ScrollToLatest();
    }

    internal void ReportSpell(AlchemyItem spell, AlchemyItem target, float before, float after, decimal lightness)
    {
        messages.Add((null, new SpellObservation(spell, target, before, after, lightness)));
        ScrollToLatest();
    }

    internal void RefreshPresentation()
    {
        if (messages.Count == 0)
            return;

        var text = new StringBuilder();
        foreach (var message in messages)
        {
            if (text.Length > 0)
                text.Append("\n\n");
            text.Append(message.Spell?.Describe(presentation) ?? message.Text);
        }

        messageText.text = text.ToString();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
    }

    private void ScrollToLatest()
    {
        RefreshPresentation();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0;
    }

    private readonly struct SpellObservation
    {
        private readonly AlchemyItem spell;
        private readonly AlchemyItem target;
        private readonly float before;
        private readonly float after;
        private readonly decimal lightness;

        public SpellObservation(AlchemyItem spell, AlchemyItem target, float before, float after, decimal lightness)
        {
            this.spell = spell;
            this.target = target;
            this.before = before;
            this.after = after;
            this.lightness = lightness;
        }

        public string Describe(AlchemyPresentation presentation)
        {
            var title = presentation.SpellName(spell);
            if (lightness == 0m)
                return $"对『{target.name}』施放『{title}』，未观察到变化";

            var observation = $"对『{target.name}』施放『{title}』，重量 {FormatWeight(before)} → {FormatWeight(after)}";
            return presentation.IsUnknownSpell(spell) ? observation :
                $"{observation}（减重 {(lightness * 100m).ToString("0.#", CultureInfo.InvariantCulture)}%）";
        }

        private static string FormatWeight(float weight) => weight.ToString("0.##", CultureInfo.InvariantCulture);
    }

#if UNITY_EDITOR
    [ContextMenu("Preview/已放置『天平』")]
    private void PreviewPlacement() => ReportOperation("已放置『天平』");

    [ContextMenu("Preview/加入了『未知的符咒』")]
    private void PreviewSpell() => ReportOperation("加入了『未知的符咒』");

    [ContextMenu("Preview/已放置『天平』", true)]
    [ContextMenu("Preview/加入了『未知的符咒』", true)]
    private bool CanPreview() => Application.isPlaying;
#endif
}
