using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 实验设施页的卡片，显示内容对应 FacilitySlot 预制体里的 Item Image / Item Name / Item Description
public sealed class FacilitySlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private Image background;
    [SerializeField] private Image itemImage;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text itemDescription;
    [SerializeField] private Color occupiedColor;
    [SerializeField] private Color emptyColor;

    [SerializeField] private GameObject weightBadge;
    [SerializeField] private TMP_Text weightText;

    [Header("标签")]
    [SerializeField] private Transform badgesRoot;
    [SerializeField] private GameObject tagBadgeTemplate;

    private readonly List<GameObject> tagBadges = new List<GameObject>();
    private readonly List<TMP_Text> tagTexts = new List<TMP_Text>();
    private ItemDragUI drag;
    private ItemSlot address;
    private ScrollRect scroll;
    private bool scrolling;

    internal void Bind(ItemDragUI drag, ItemSlot address)
    {
        this.drag = drag;
        this.address = address;
        if (scroll == null)
            scroll = GetComponentInParent<ScrollRect>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        scrolling = !drag.Begin(address, eventData, RoomDragMode.LabFacility) && scroll != null && scroll.content != null;
        if (scrolling)
            scroll.OnBeginDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (scrolling)
            scroll.OnDrag(eventData);
        else
            drag.UpdatePosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (scrolling)
        {
            scrolling = false;
            scroll.OnEndDrag(eventData);
            return;
        }

        drag.End(eventData);
    }

    internal void Display(InventoryEntry entry)
    {
        var occupied = entry != null;
        background.color = occupied ? occupiedColor : emptyColor;
        DisplayBadges(entry?.Item);

        if (!occupied)
        {
            itemImage.gameObject.SetActive(false);
            itemName.gameObject.SetActive(false);
            itemDescription.gameObject.SetActive(false);
            return;
        }

        var item = entry.Item;
        itemImage.gameObject.SetActive(item.icon != null);
        itemImage.sprite = item.icon;
        itemName.gameObject.SetActive(true);
        itemName.text = item.name;
        itemDescription.gameObject.SetActive(!string.IsNullOrEmpty(item.description));
        itemDescription.text = item.description;
    }

    private void DisplayBadges(AlchemyItem item)
    {
        weightBadge.SetActive(ItemCardUI.SetWeightText(weightText, item));
        var count = 0;
        if (item?.tags != null)
        {
            foreach (var tag in item.tags)
            {
                if (tag == null || !tag.showInCard)
                    continue;

                var label = string.IsNullOrWhiteSpace(tag.label) ? tag.id : tag.label;
                if (string.IsNullOrWhiteSpace(label) || label.Trim() == "重量" ||
                    string.Equals(label.Trim(), "weight", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (count == tagBadges.Count)
                {
                    var badge = Instantiate(tagBadgeTemplate, badgesRoot);
                    tagBadges.Add(badge);
                    tagTexts.Add(badge.GetComponentInChildren<TMP_Text>(true));
                }

                tagTexts[count].text = string.IsNullOrEmpty(tag.value) ? label : $"{label}: {tag.value}";
                count++;
            }
        }

        for (var i = 0; i < tagBadges.Count; i++)
            tagBadges[i].SetActive(i < count);
    }
}
