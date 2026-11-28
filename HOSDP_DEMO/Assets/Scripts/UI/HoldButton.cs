using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class HoldButton : Selectable
{
    [SerializeField, Min(0.1f)] private float duration = 0.8f;
    [SerializeField] private Image progress;

    private int? pointerId;
    private bool submitHolding;
    private float elapsed;

    internal event Action Completed;

    internal void ValidateReferences()
    {
        if (progress == null || duration <= 0f)
            throw new InvalidOperationException("长按按钮缺少进度图或有效的长按时长。");
    }

    internal void CancelHold()
    {
        pointerId = null;
        submitHolding = false;
        elapsed = 0f;
        if (progress != null)
            progress.fillAmount = 0f;
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button == PointerEventData.InputButton.Left && IsInteractable() &&
            !pointerId.HasValue && !submitHolding)
            pointerId = eventData.pointerId;
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);
        if (eventData.button == PointerEventData.InputButton.Left && pointerId == eventData.pointerId)
            CancelHold();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        if (pointerId == eventData.pointerId)
            CancelHold();
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        CancelHold();
    }

    protected override void OnDisable()
    {
        CancelHold();
        base.OnDisable();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            CancelHold();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            CancelHold();
    }

    private void Update()
    {
        if (!IsInteractable())
        {
            CancelHold();
            return;
        }

        if (!pointerId.HasValue && EventSystem.current?.currentSelectedGameObject == gameObject)
        {
            var input = EventSystem.current.currentInputModule as InputSystemUIInputModule;
            var submit = input?.submit?.action;
            if (submitHolding && submit?.IsPressed() != true)
                CancelHold();
            else if (submit?.WasPressedThisFrame() == true && submit.IsPressed())
                submitHolding = true;
        }

        if (!pointerId.HasValue && !submitHolding)
            return;

        elapsed += Time.unscaledDeltaTime;
        progress.fillAmount = elapsed / duration;
        if (elapsed < duration)
            return;

        CancelHold();
        Completed?.Invoke();
    }
}
