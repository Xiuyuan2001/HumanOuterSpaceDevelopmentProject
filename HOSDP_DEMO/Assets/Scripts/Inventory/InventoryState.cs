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
}

// 每个物品的信息 - 包括物品本身、归属位置、显示模式、是否允许放入工作台、数量
internal sealed class InventoryEntry
{
    public InventoryEntry(AlchemyItem item, ItemSlot home, BagConfig bag, int quantity)
        : this(item, home, bag.ShowsFieldText, bag.AllowsWorkbench, quantity, new SpellBuffs(item))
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
}

// Inventory Model
public sealed class InventoryState
{
    private readonly BagConfig[] bagConfigs;            // 背包条目
    private readonly Dictionary<string, AlchemyItem> catalog = new Dictionary<string, AlchemyItem>();    // item.id - item 映射
    private readonly InventoryEntry[][] bags;           // 背包的物品栈
    private readonly InventoryEntry[] workbench;
    private readonly Dictionary<ItemSlot, (AlchemyItem Item, int Quantity)> labReturns = new();

    internal bool HasWorkbenchItems => Array.Exists(workbench, entry => entry != null);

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

        workbench = new InventoryEntry[config.GetWorkbenchSlots().Count];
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
        if (item == null || quantity < 1 || !TryFindAddSlot(item, quantity, out var target))
            return false;

        if (AddToBagSlot(target, item, quantity))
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

    // 无限物品取用时只要求该物品已在背包。
    public bool TryUse(string itemId, int quantity = 1) =>
        FindItem(itemId)?.unlimited == true
            ? quantity > 0 && GetQuantity(itemId) > 0
            : TryRemove(itemId, quantity);

    internal InventoryEntry GetItem(ItemSlot slot) =>
        slot.IsWorkbench ? workbench[slot.Index] : bags[slot.Bag][slot.Index];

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
        return entry?.Item.kind == BagKind.Field && entry.AllowsWorkbench ? entry : null;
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

    // 调用方已通过当前拖拽校验，并且效果已经更新目标实例。
    internal void SpendSpell(ItemSlot source, InventoryEntry entry)
    {
        if (entry.Item.unlimited)
            return;

        RemoveOne(source, entry);
        Changed?.Invoke();
    }

    private void RemoveOne(ItemSlot source, InventoryEntry entry)
    {
        if (--entry.Quantity == 0)
            bags[source.Bag][source.Index] = null;
    }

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

    internal bool TryPlace(ItemSlot source, int target)
    {
        if (workbench[target] != null)
            return false;

        var entry = GetMovableItem(source);
        if (entry == null)
            return false;

        if (source.IsWorkbench)
        {
            workbench[target] = entry;
            workbench[source.Index] = null;
        }
        else
        {
            workbench[target] = entry.WithQuantity(1);
            if (!entry.Item.unlimited)
                RemoveOne(source, entry);
        }

        Changed?.Invoke();
        return true;
    }

    internal bool TryReturn(ItemSlot source, int targetBag)
    {
        if (!source.IsWorkbench)
            return false;

        var entry = workbench[source.Index];
        if (entry == null || entry.Home.Bag != targetBag)
            return false;

        if (!entry.Item.unlimited)
        {
            if (GetItem(entry.Home)?.Quantity == int.MaxValue)
                return false;
            AddToBagSlot(entry.Home, entry.Item, 1);
        }

        workbench[source.Index] = null;
        Changed?.Invoke();
        return true;
    }

    internal bool TryCommitSmelt(string outputId, int quantity, out AlchemyItem output)
    {
        output = FindItem(outputId);
        // 配方覆盖整张工作台。先确认产物能入包，再一次性清空已占用槽。
        if (output == null || output.kind != BagKind.Spell || quantity < 1 ||
            !TryFindAddSlot(output, quantity, out var target))
            return false;

        Array.Clear(workbench, 0, workbench.Length);
        AddToBagSlot(target, output, quantity);
        Changed?.Invoke();
        return true;
    }

    internal AlchemyItem FindItem(string itemId) =>
        itemId != null && catalog.TryGetValue(itemId, out var item) ? item : null;

    private bool TryFindAddSlot(AlchemyItem item, int quantity, out ItemSlot target)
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
                if (existing != null && existing.Item.id == item.id &&
                    (item.unlimited || int.MaxValue - existing.Quantity >= quantity))
                {
                    target = slot;
                    return true;
                }

                if (free == null && existing == null && !IsReservedForAnotherItem(slot, item))
                    free = slot;
            }
        }

        target = free.GetValueOrDefault();
        return free.HasValue;
    }

    // 有限字段暂时离开库存时，来源位置保留给同一物品。
    private bool IsReservedForAnotherItem(ItemSlot slot, AlchemyItem item)
    {
        foreach (var entry in workbench)
            if (entry != null && !entry.Item.unlimited && entry.Item.id != item.id &&
                entry.Home.Bag == slot.Bag && entry.Home.Index == slot.Index)
                return true;
        return false;
    }

    private bool AddToBagSlot(ItemSlot target, AlchemyItem item, int quantity)
    {
        var existing = bags[target.Bag][target.Index];
        if (existing == null)
        {
            bags[target.Bag][target.Index] = new InventoryEntry(
                item, target, bagConfigs[target.Bag], item.unlimited ? 1 : quantity);
            return true;
        }

        if (item.unlimited)
            return false;

        existing.Quantity += quantity;
        return true;
    }
}
