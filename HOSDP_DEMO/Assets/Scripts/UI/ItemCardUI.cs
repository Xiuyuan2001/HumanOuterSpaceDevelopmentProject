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
    [SerializeField] private Graphic guessUnderline;
    [SerializeField] private TMP_Text fieldDetails;
    [SerializeField] private Color occupiedColor;
    [SerializeField] private Color emptyColor;

    private bool guessEditing;
    private bool displaysField;
    private bool hasGuess;
    protected string DisplayedFieldId { get; private set; }

    internal void Display(InventoryEntry entry, AlchemyPresentation presentation)
    {
        var occupied = entry != null;
        var item = entry?.Item;
        var isField = item?.kind == BagKind.Field;
        var isSpell = item?.kind == BagKind.Spell;
        displaysField = occupied && !isSpell && (isField || entry.ShowsFieldText);
        DisplayedFieldId = isField ? item.id : null;
        var guess = isField ? presentation.Knowledge.GetGuess(item.id) : string.Empty;
        hasGuess = guess.Length > 0;
        background.color = occupied ? occupiedColor : emptyColor;
        title.gameObject.SetActive(displaysField && !guessEditing);
        field.gameObject.SetActive(displaysField);
        itemName.gameObject.SetActive(occupied && !displaysField);
        stackSize.gameObject.SetActive(false);
        weightText.gameObject.SetActive(SetWeightText(weightText, item));
        if (icon != null)
        {
            icon.sprite = isSpell ? presentation.SpellIcon(item) : item?.icon;
            icon.gameObject.SetActive(!displaysField && icon.sprite != null);
        }

        if (buffText != null)
        {
            var description = isSpell ? presentation.SpellDescription(item) : string.Empty;
            if (isSpell && !presentation.IsUnknownSpell(item) && !entry.Buffs.IsEmpty)
                description = string.IsNullOrEmpty(description) ? entry.Buffs.Summary :
                    $"{description}\n{entry.Buffs.Summary}";

            buffText.text = description;
            buffText.gameObject.SetActive(!string.IsNullOrEmpty(description));
        }

        if (guessUnderline != null)
            guessUnderline.gameObject.SetActive(hasGuess && !guessEditing);

        if (fieldDetails != null)
        {
            var reveal = isField && presentation.Knowledge.DeveloperMode;
            fieldDetails.text = reveal ? string.IsNullOrEmpty(item.description) ? item.name :
                $"{item.name} · {item.description}" : string.Empty;
            fieldDetails.gameObject.SetActive(reveal);
        }

        if (!occupied)
            return;

        if (displaysField)
        {
            title.text = isField ? guess.Length == 0 ? "???" : guess : item.fieldLabel;
            field.text = item.fieldText;
        }
        else
        {
            itemName.text = isSpell ? presentation.SpellName(item) : item.name;
        }
    }

    internal RectTransform SetGuessEditing(bool editing)
    {
        guessEditing = editing;
        title.gameObject.SetActive(displaysField && !editing);
        if (guessUnderline != null)
            guessUnderline.gameObject.SetActive(hasGuess && !editing);
        return title.rectTransform;
    }

    internal static bool SetWeightText(TMP_Text text, AlchemyItem item)
    {
        var weight = item?.weight ?? 0f;
        var showsWeight = weight > 0f;
        text.text = showsWeight ? $"重量: {weight.ToString(CultureInfo.InvariantCulture)}" : string.Empty;
        return showsWeight;
    }
}
