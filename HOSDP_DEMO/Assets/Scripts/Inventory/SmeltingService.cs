using System.Collections.Generic;

internal enum SmeltingResult
{
    Empty,
    Stored,
    OutputUnavailable
}

internal sealed class SmeltingService
{
    private readonly AlchemyDemoConfig config;
    private readonly InventoryState inventory;
    private readonly Dictionary<string, int> slotIndices = new Dictionary<string, int>();
    private readonly int slotCount;

    public SmeltingService(AlchemyDemoConfig config, InventoryState inventory)
    {
        this.config = config;
        this.inventory = inventory;
        var slots = config.GetWorkbenchSlots();
        slotCount = slots.Count;

        for (var i = 0; i < slotCount; i++)
        {
            var id = slots[i].id;
            if (!string.IsNullOrEmpty(id))
                slotIndices[id] = i;
        }
    }

    public SmeltingResult Smelt(out AlchemyItem output)
    {
        output = null;
        var contents = new InventoryEntry[slotCount];
        var occupied = 0;
        for (var i = 0; i < slotCount; i++)
        {
            contents[i] = inventory.GetItem(ItemSlot.OnWorkbench(i));
            if (contents[i] != null)
                occupied++;
        }

        if (occupied == 0)
            return SmeltingResult.Empty;

        foreach (var recipe in config.recipes)
            if (recipe != null && Matches(recipe, contents, occupied))
                return StoreResult(recipe.resultItemId, recipe.resultQuantity, out output);

        return StoreResult(config.failedSpellId, 1, out output);
    }

    private bool Matches(SmeltingRecipe recipe, InventoryEntry[] contents, int occupied)
    {
        if (recipe.ingredients.Length != occupied)
            return false;

        var matchedSlots = new HashSet<int>();
        foreach (var ingredient in recipe.ingredients)
        {
            if (ingredient == null || ingredient.quantity != 1 || ingredient.slotId == null ||
                !slotIndices.TryGetValue(ingredient.slotId, out var index) || !matchedSlots.Add(index))
                return false;

            var entry = contents[index];
            if (entry == null || entry.Item.id != ingredient.itemId)
                return false;
        }

        return true;
    }

    private SmeltingResult StoreResult(string itemId, int quantity, out AlchemyItem output) =>
        inventory.TryCommitSmelt(itemId, quantity, out output) ? SmeltingResult.Stored : SmeltingResult.OutputUnavailable;
}
