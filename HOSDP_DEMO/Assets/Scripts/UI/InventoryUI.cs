using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class InventoryUI : SlotPanelUI, IDropHandler
{
    [SerializeField] private RectTransform tabsRoot;
    [SerializeField] private Button tabPrefab;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform pagePrefab;
    [SerializeField] private ItemSlotUI slotPrefab;
    [SerializeField] private ItemSlotUI spellSlotPrefab;
    [SerializeField] private FacilitySlotUI facilitySlotPrefab;
    [SerializeField] private TMP_InputField fieldGuessPrefab;
    [SerializeField] private Color selectedTab;
    [SerializeField] private Color idleTab;

    private AlchemyDemoConfig config;
    private Func<GameObject, Transform, GameObject> spawn;
    private int bagCount;
    private int selectedBag = -1;
    private TMP_InputField guessEditor;
    private ItemSlotUI editingCard;
    private string editingFieldId;

    internal void ValidateReferences()
    {
        if (tabsRoot == null || tabPrefab == null || scroll == null || scroll.viewport == null ||
            pagePrefab == null || slotPrefab == null || facilitySlotPrefab == null || fieldGuessPrefab == null)
            throw new InvalidOperationException("共享背包缺少标签、滚动区域、卡片或字段输入框引用。");
    }

    protected override void BuildLayout(AlchemyDemoConfig config, Func<GameObject, Transform, GameObject> spawn)
    {
        this.config = config;
        this.spawn = spawn;
        bagCount = config.bags.Length;
        EnsureChildren(tabsRoot, tabPrefab, bagCount, spawn);
        EnsureChildren(scroll.viewport, pagePrefab, bagCount, spawn);

        for (var i = 0; i < bagCount; i++)
        {
            var bagIndex = i;
            var bag = config.bags[i];
            var tab = tabsRoot.GetChild(i).GetComponent<Button>();
            tab.name = bag.label;
            tab.GetComponentInChildren<TMP_Text>(true).text = bag.label;
            var page = scroll.viewport.GetChild(i);
            page.name = bag.label;
            // An editor preview may have serialized cards for a different bag order.
            var nextMatchingSlot = 0;
            for (var j = 0; j < page.childCount; j++)
            {
                var child = page.GetChild(j);
                var matches = bag.kind == BagKind.Facility
                    ? child.TryGetComponent<FacilitySlotUI>(out _)
                    : child.TryGetComponent<ItemSlotUI>(out _);
                if (matches)
                    child.SetSiblingIndex(nextMatchingSlot++);
            }

            if (Drag != null)
                tab.onClick.AddListener(() => SelectBag(bagIndex));
        }

        SelectBag(config.DefaultBagIndex);
    }

    internal void Open(BagKind kind)
    {
        var index = Array.FindIndex(config.bags, bag => bag.kind == kind);
        SelectBag(index >= 0 ? index : config.DefaultBagIndex);
    }

    // 卡片数量跟随背包里的实际物品，增删物品后重新生成
    private protected override void RebuildSlots()
    {
        if (editingCard != null)
            FinishGuess(guessEditor.text);

        ResetRefreshers();
        for (var i = 0; i < bagCount; i++)
            BuildBagSlots(i, scroll.viewport.GetChild(i));
    }

    private void BuildBagSlots(int bagIndex, Transform page)
    {
        var occupied = GetOccupiedSlots(bagIndex);
        var kind = config.bags[bagIndex].kind;
        var isFacility = kind == BagKind.Facility;
        Action<Transform, ItemSlot> bind = isFacility ? BindFacilitySlot : BindItemSlot;
        if (kind == BagKind.Field && Drag != null)
            bind = (card, address) => BindItemSlot(card, address, BeginGuess);
        Component prefab = isFacility ? facilitySlotPrefab
            : kind == BagKind.Spell && spellSlotPrefab != null ? spellSlotPrefab
            : slotPrefab;
        for (var i = 0; i < occupied.Count; i++)
        {
            if (i == page.childCount || page.GetChild(i).GetComponent(prefab.GetType()) == null)
                spawn(prefab.gameObject, page).transform.SetSiblingIndex(i);
        }

        BuildSlots(page, prefab, occupied.Count, spawn,
            index => ItemSlot.InBag(bagIndex, occupied[index]),
            (child, index) => child.name = $"Slot {occupied[index] + 1:D2}",
            bind);
    }

    private void SelectBag(int index)
    {
        if (editingCard != null)
            FinishGuess(guessEditor.text);
        Drag?.Cancel();
        selectedBag = index;
        for (var i = 0; i < bagCount; i++)
        {
            var selected = i == index;
            tabsRoot.GetChild(i).GetComponent<Button>().image.color = selected ? selectedTab : idleTab;
            scroll.viewport.GetChild(i).gameObject.SetActive(selected);
        }

        scroll.content = index >= 0 ? (RectTransform)scroll.viewport.GetChild(index) : null;
        scroll.StopMovement();
        if (scroll.content != null)
            scroll.verticalNormalizedPosition = 1;
    }

    private void BeginGuess(ItemSlotUI card, string fieldId)
    {
        if (editingCard == card)
            return;

        if (editingCard != null)
            FinishGuess(guessEditor.text);

        if (guessEditor == null)
        {
            guessEditor = Instantiate(fieldGuessPrefab, transform);
            guessEditor.onEndEdit.AddListener(text => FinishGuess(text, guessEditor.wasCanceled));
        }

        editingCard = card;
        editingFieldId = fieldId;
        var title = card.SetGuessEditing(true);
        var editorRect = (RectTransform)guessEditor.transform;
        editorRect.SetParent(title.parent, false);
        editorRect.anchorMin = title.anchorMin;
        editorRect.anchorMax = title.anchorMax;
        editorRect.offsetMin = title.offsetMin;
        editorRect.offsetMax = title.offsetMax;
        editorRect.SetAsLastSibling();
        guessEditor.SetTextWithoutNotify(Presentation.Knowledge.GetGuess(fieldId));
        guessEditor.gameObject.SetActive(true);
        guessEditor.Select();
        guessEditor.ActivateInputField();
    }

    private void FinishGuess(string text, bool canceled = false)
    {
        if (editingCard == null)
            return;

        var fieldId = editingFieldId;
        var card = editingCard;
        editingCard = null;
        editingFieldId = null;
        guessEditor.gameObject.SetActive(false);
        guessEditor.transform.SetParent(transform, false);
        var eventSystem = EventSystem.current;
        if (eventSystem != null && !eventSystem.alreadySelecting &&
            eventSystem.currentSelectedGameObject == guessEditor.gameObject)
            eventSystem.SetSelectedGameObject(null);
        card.SetGuessEditing(false);
        if (!canceled)
            Presentation.Knowledge.SaveGuess(fieldId, text);
    }

    protected override void OnDisable()
    {
        if (editingCard != null)
            FinishGuess(guessEditor.text);
        base.OnDisable();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (selectedBag >= 0)
            Drag?.DropOnBag(selectedBag, eventData);
    }
}
