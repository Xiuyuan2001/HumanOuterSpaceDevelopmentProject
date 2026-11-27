using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// <summary> 合成台/背包的 字段CardUI 组件 </summary>
public abstract class ItemCardUI : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text field;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text stackSize;
    [SerializeField] private TMP_Text weightText;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text buffText;
    [SerializeField] private Color occupiedColor;
    [SerializeField] private Color emptyColor;

    internal void Display(InventoryEntry entry, int? draggedQuantity = null)
    {
        var occupied = entry != null;
        var showsFieldText = occupied && entry.ShowsFieldText;
        background.color = occupied ? occupiedColor : emptyColor;
        title.gameObject.SetActive(showsFieldText);
        field.gameObject.SetActive(showsFieldText);
        itemName.gameObject.SetActive(occupied && !showsFieldText);
        stackSize.gameObject.SetActive(occupied && entry.Item.kind != BagKind.Facility);
        weightText.gameObject.SetActive(SetWeightText(weightText, entry?.Item));
        if (icon != null)
        {
            var showsIcon = occupied && !showsFieldText && entry.Item.icon != null;
            icon.gameObject.SetActive(showsIcon);
            if (showsIcon)
                icon.sprite = entry.Item.icon;
        }

        if (buffText != null)
        {
            var showsBuffs = occupied && !entry.Buffs.IsEmpty;
            buffText.gameObject.SetActive(showsBuffs);
            if (showsBuffs)
                buffText.text = entry.Buffs.Summary;
        }

        if (!occupied)
            return;

        stackSize.text = (draggedQuantity ?? entry.Quantity).ToString();
        if (showsFieldText)
        {
            title.text = entry.Item.fieldLabel;
            field.text = entry.Item.fieldText;
        }
        else
        {
            itemName.text = entry.Item.name;
        }
    }

    internal static bool SetWeightText(TMP_Text text, AlchemyItem item)
    {
        var weight = item?.weight ?? 0f;
        var showsWeight = weight > 0f;
        text.text = showsWeight ? $"重量: {weight.ToString(CultureInfo.InvariantCulture)}" : string.Empty;
        return showsWeight;
    }
}
