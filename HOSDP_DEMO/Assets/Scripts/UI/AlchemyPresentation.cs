using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class AlchemyPresentation
{
    private readonly HashSet<string> recipeSpells = new(StringComparer.Ordinal);
    private readonly Sprite unknownSpellIcon;

    public AlchemyPresentation(AlchemyDemoConfig config, AlchemyKnowledge knowledge)
    {
        Knowledge = knowledge;
        unknownSpellIcon = config.unknownSpellIcon;
        foreach (var recipe in config.recipes)
            if (recipe != null && recipe.resultItemId != config.failedSpellId)
                recipeSpells.Add(recipe.resultItemId);
    }

    public AlchemyKnowledge Knowledge { get; }

    public bool IsUnknownSpell(AlchemyItem item) =>
        item.kind == BagKind.Spell && recipeSpells.Contains(item.id) &&
        !Knowledge.DeveloperMode && !Knowledge.IsIdentified(item.id);

    public string SpellName(AlchemyItem item) => IsUnknownSpell(item) ? "未知的符咒" : item.name;
    public Sprite SpellIcon(AlchemyItem item) => IsUnknownSpell(item) ? unknownSpellIcon : item.icon;
    public string SpellDescription(AlchemyItem item) => IsUnknownSpell(item) ? "尚未解密" : item.description;
}
