using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LabStatusUI : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private TMP_Text messageText;

    private readonly List<string> messages = new List<string>();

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

        messages.Add(message);
        messageText.text = string.Join("\n\n", messages);
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0;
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
