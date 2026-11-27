using System;
using System.Collections.Generic;

internal readonly struct ItemSlot
{
    private const int WorkbenchBag = -1;        // 工作台槽位的背包索引，默认是负数，避免和背包索引冲突

    private ItemSlot(int bag, int index)
    {
        Bag = bag;                  // 归属于哪个背包 或者 工作台
        Index = index;              // 在背包或工作台中的索引
    }

    public int Bag { get; }
    public int Index { get; }
    public bool IsWorkbench => Bag == WorkbenchBag;

    public static ItemSlot InBag(int bag, int index) => new ItemSlot(bag, index);
    public static ItemSlot OnWorkbench(int index) => new ItemSlot(WorkbenchBag, index);
    public bool IsSameSlot(ItemSlot other) => Bag == other.Bag && Index == other.Index;
}

// 每个物品的信息 - 包括物品本身、归属位置、显示模式、是否允许放入工作台、数量
internal sealed class InventoryEntry
{
    public InventoryEntry(AlchemyItem item, ItemSlot home, BagConfig bag, int quantity, SpellBuffs buffs = null)
        : this(item, home, bag.ShowsFieldText, bag.AllowsWorkbench, quantity, buffs ?? SpellBuffs.Empty)
    {
    }

    private InventoryEntry(AlchemyItem item, ItemSlot home, bool showsFieldText, bool allowsWorkbench, int quantity, SpellBuffs buffs)
    {
        Item = item;
        Home = home;
        ShowsFieldText = showsFieldText;
        AllowsWorkbench = allowsWorkbench;
        Quantity = quantity;
        Buffs = buffs;
    }

    public AlchemyItem Item { get; }
    public ItemSlot Home { get; }
    public bool ShowsFieldText { get; }
    public bool AllowsWorkbench { get; }
    public int Quantity { get; set; }
    public SpellBuffs Buffs { get; }

    public InventoryEntry WithQuantity(int quantity) =>
        new InventoryEntry(Item, Home, ShowsFieldText, AllowsWorkbench, quantity, Buffs);

    public bool Matches(AlchemyItem item, SpellBuffs buffs) => Item.id == item.id && Buffs.Equals(buffs);
}

// Inventory Model
public sealed class InventoryState
{
    private readonly BagConfig[] bagConfigs;            // 背包条目
    private readonly Dictionary<string, AlchemyItem> catalog = new Dictionary<string, AlchemyItem>();    // item.id - item 映射
    private readonly InventoryEntry[][] bags;           // 背包的物品栈
    private readonly WorkbenchStack[] workbench;
    private readonly Dictionary<ItemSlot, (AlchemyItem Item, int Quantity)> labReturns = new();

    // Model 的构造函数，初始化背包和工作台的物品栈
    public InventoryState(AlchemyDemoConfig config)
    {
        config.Validate();
        bagConfigs = config.bags;
        foreach (var item in config.items)
            if (item != null && !string.IsNullOrWhiteSpace(item.id))
                catalog[item.id] = item;

        bags = new InventoryEntry[bagConfigs.Length][];
        for (var bagIndex = 0; bagIndex < bags.Length; bagIndex++)
        {
            var bag = bagConfigs[bagIndex];
            bags[bagIndex] = new InventoryEntry[bag.SlotCount];
            for (var i = 0; i < bag.startingItems.Count; i++)
            {
                var seed = bag.startingItems[i];
                if (seed == null)
                    continue;

                var item = string.IsNullOrEmpty(seed.itemId)
                    ? seed.ReadLegacyItem(bag.kind, bagIndex, i)
                    : FindItem(seed.itemId);
                if (item == null || item.kind != bag.kind)
                    continue;

                if (bag.kind == BagKind.Facility)
                    foreach (var hostId in item.HostFacilityIds)
                        if (FindItem(hostId)?.IsStandaloneFacility != true)
                            throw new InvalidOperationException(
                                $"实验设施物品『{item.id}』的宿主『{hostId}』必须是目录中的独立设施。");

                catalog[item.id] = item;
                bags[bagIndex][i] = new InventoryEntry(item, ItemSlot.InBag(bagIndex, i), bag, Math.Max(1, seed.quantity));
            }
        }

        workbench = new WorkbenchStack[config.GetWorkbenchSlots().Count];
    }

    public event Action Changed;        // Changed 事件 - 后续升级 事件总线 统一注册/反注册管理

    // 库存查询、移除和使用仅作用于背包中的数量
    public long GetQuantity(string itemId)
    {
        long quantity = 0;
        foreach (var bag in bags)
            foreach (var stack in bag)
                if (stack != null && stack.Item.id == itemId)
                    quantity += stack.Quantity;

        return quantity;
    }

    public bool TryAdd(string itemId, int quantity = 1)
    {
        var item = FindItem(itemId);

        // target（ItemSlot） 包含 bag 和 index，表示物品要放入的背包和格子索引
        if (item == null || quantity < 1 || !TryFindAddSlot(item, quantity, SpellBuffs.Empty, out var target))
            return false;

        AddToBagSlot(target, item, quantity);

        Changed?.Invoke();
        return true;
    }

    public bool TryRemove(string itemId, int quantity = 1)
    {
        if (quantity < 1 || GetQuantity(itemId) < quantity)
            return false;

        foreach (var bag in bags)
        {
            for (var i = 0; i < bag.Length && quantity > 0; i++)
            {
                var stack = bag[i];
                if (stack == null || stack.Item.id != itemId)
                    continue;

                var removed = Math.Min(stack.Quantity, quantity);
                stack.Quantity -= removed;
                quantity -= removed;

                // 如果扣完了就把格子清空
                if (stack.Quantity == 0)
                    bag[i] = null;
            }
        }

        Changed?.Invoke();
        return true;
    }

    // 供道具使用入口在效果执行成功后扣减库存
    public bool TryUse(string itemId, int quantity = 1) => TryRemove(itemId, quantity);

    internal InventoryEntry GetItem(ItemSlot slot) =>
        slot.IsWorkbench ? workbench[slot.Index]?.DisplayEntry : bags[slot.Bag][slot.Index];

    // 背包里实际有物品的格子索引，UI 按这些位置生成卡片
    internal List<int> GetOccupiedSlots(int bag)
    {
        var slots = new List<int>();
        for (var i = 0; i < bags[bag].Length; i++)
            if (bags[bag][i] != null)
                slots.Add(i);
        return slots;
    }

    // 能否放入工作台的判定
    internal InventoryEntry GetMovableItem(ItemSlot slot)
    {
        var entry = GetItem(slot);
        return entry?.AllowsWorkbench == true ? entry : null;
    }

    internal InventoryEntry GetLabMovableItem(ItemSlot slot)
    {
        var entry = slot.IsWorkbench ? null : GetItem(slot);
        return entry?.Item.kind is BagKind.Facility or BagKind.Spell ? entry : null;
    }

    internal bool TryTakeFacility(ItemSlot source, InventoryEntry entry)
    {
        if (GetLabMovableItem(source) != entry || entry.Item.kind != BagKind.Facility || entry.Item.unlimited)
            return false;

        labReturns.TryGetValue(source, out var reserved);
        labReturns[source] = (entry.Item, reserved.Quantity + 1);
        RemoveOne(source, entry);
        Changed?.Invoke();
        return true;
    }

    internal bool CanSpendSpell(ItemSlot source, InventoryEntry entry) =>
        GetLabMovableItem(source) == entry && entry.Item.kind == BagKind.Spell;

    internal bool TrySpendSpell(ItemSlot source, InventoryEntry entry)
    {
        if (!CanSpendSpell(source, entry))
            return false;

        RemoveOne(source, entry);
        Changed?.Invoke();
        return true;
    }

    private void RemoveOne(ItemSlot source, InventoryEntry entry)
    {
        if (--entry.Quantity == 0)
            bags[source.Bag][source.Index] = null;
    }

    internal void NotifyChanged() => Changed?.Invoke();

    internal void ReturnLabItems()
    {
        if (labReturns.Count == 0)
            return;

        foreach (var reservation in labReturns)
            AddToBagSlot(reservation.Key, reservation.Value.Item, reservation.Value.Quantity);
        labReturns.Clear();
        Changed?.Invoke();
    }

    internal bool IsStandaloneFacility(string itemId) => FindItem(itemId)?.IsStandaloneFacility == true;

    // target 代表要放入的工作台槽位索引，source 代表要移动的物品来源格子
    internal bool TryPlace(ItemSlot source, int target)
    {
        // 如果源格子和目标格子是同一个工作台槽位，就跳过 
        if (source.IsWorkbench && source.Index == target)
            return false;

        var entry = GetMovableItem(source);
        var targetStack = workbench[target];

        if (entry == null)
            return false;

        var quantity = source.IsWorkbench ? entry.Quantity : 1;
        if (targetStack != null && !targetStack.CanAdd(entry, quantity))
            return false;

        if (source.IsWorkbench)
        {
            if (targetStack == null)
                workbench[target] = workbench[source.Index];
            else
                targetStack.Merge(workbench[source.Index]);
            workbench[source.Index] = null;
        }
        else
        {
            if (targetStack == null)
                workbench[target] = targetStack = new WorkbenchStack();
            targetStack.Add(entry, quantity);

            entry.Quantity -= quantity;
            if (entry.Quantity == 0)
                bags[source.Bag][source.Index] = null;
        }

        Changed?.Invoke();
        return true;
    }

    // 回包逻辑
    internal bool TryReturn(ItemSlot source, int targetBag)
    {
        if (!source.IsWorkbench)
            return false;

        var stack = workbench[source.Index];
        if (stack == null)
            return false;

        var canReturn = false;
        foreach (var portion in stack.Portions)
        {
            if (portion.Home.Bag != targetBag)
                continue;

            var existing = bags[targetBag][portion.Home.Index];
            if (existing != null && int.MaxValue - existing.Quantity < portion.Quantity)
                return false;
            canReturn = true;
        }

        if (!canReturn)
            return false;

        for (var i = stack.Portions.Count - 1; i >= 0; i--)
        {
            var portion = stack.Portions[i];
            if (portion.Home.Bag == targetBag)
            {
                AddToBagSlot(portion.Home, portion.Item, portion.Quantity, portion.Buffs);
                stack.RemovePortionAt(i);
            }
        }

        if (stack.Quantity == 0)
            workbench[source.Index] = null;
        Changed?.Invoke();
        return true;
    }

    internal bool TryCommitSmelt(int[] ingredients, string outputId, int quantity, SpellBuffs buffs, out AlchemyItem output)
    {
        output = FindItem(outputId);
        // 先为产物找位置，再一次性扣材料并增加产物
        if (output == null || output.kind != BagKind.Spell || quantity < 1 ||
            !TryFindAddSlot(output, quantity, buffs, out var target))
            return false;

        for (var i = 0; i < ingredients.Length; i++)
        {
            var amount = ingredients[i];
            if (amount == 0)
                continue;

            var stack = workbench[i];
            stack.Consume(amount);
            if (stack.Quantity == 0)
                workbench[i] = null;
        }

        AddToBagSlot(target, output, quantity, buffs);
        Changed?.Invoke();
        return true;
    }

    internal AlchemyItem FindItem(string itemId) =>
        itemId != null && catalog.TryGetValue(itemId, out var item) ? item : null;

    private bool TryFindAddSlot(AlchemyItem item, int quantity, SpellBuffs buffs, out ItemSlot target)
    {
        ItemSlot? free = null;
        for (var bag = 0; bag < bags.Length; bag++)
        {
            if (bagConfigs[bag].kind != item.kind)
                continue;

            for (var i = 0; i < bags[bag].Length; i++)
            {
                var slot = ItemSlot.InBag(bag, i);
                // 实验中的有限器材保留原格，归还时直接恢复。
                if (labReturns.ContainsKey(slot))
                    continue;

                var existing = bags[bag][i];
                if (existing != null && existing.Matches(item, buffs) && int.MaxValue - existing.Quantity >= quantity)
                {
                    target = slot;
                    return true;
                }

                if (free == null && existing == null && !IsReservedForAnotherItem(slot, item, buffs))
                    free = slot;
            }
        }

        target = free.GetValueOrDefault();
        return free.HasValue;
    }

    // 台上的字段保留来源位置，避免中途入包的其他物品占用原格
    private bool IsReservedForAnotherItem(ItemSlot slot, AlchemyItem item, SpellBuffs buffs)
    {
        foreach (var stack in workbench)
            if (stack != null && !stack.Portions[0].Matches(item, buffs) && stack.ContainsHome(slot))
                return true;
        return false;
    }

    private void AddToBagSlot(ItemSlot target, AlchemyItem item, int quantity, SpellBuffs buffs = null)
    {
        var existing = bags[target.Bag][target.Index];
        if (existing == null)
            bags[target.Bag][target.Index] = new InventoryEntry(item, target, bagConfigs[target.Bag], quantity, buffs);
        else
            existing.Quantity += quantity;
    }
}
