using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// <summary> DEMO 阶段统一的 Data 配置，后续再细拆 </summary>

// 背包枚举
public enum BagKind
{
    Field,          // 字段背包
    Facility,       // 实验设施
    Spell           // 符咒背包
}

// 控制背包物品卡片显示的内容。
public enum BagItemDisplay
{
    // 根据背包类型显示物品名称或字段标签和符号 - 会根据 BagKind 去设定 bool
    ByBagKind,

    // 显示物品名称
    Name,

    // 显示字段标签和符号
    FieldText
}

// 控制某个背包的物品能否放入合成台 - 跟随背包 - TODO：涉及到其他背包、其他场景，后续补充
public enum BagWorkbenchAccess
{
    ByBagKind,

    // 禁止该背包的物品放入合成台
    Blocked,

    // 允许该背包的物品放入合成台的空格
    Allowed
}


// 物品的通用标签，用于背包卡片显示。
[Serializable]
public sealed class ItemTag
{
    [Tooltip("标签 ID，如 equipment、prop")]
    public string id;

    [Tooltip("卡片上显示的标签名称，如 材质；留空时回退为 id")]
    public string label;

    [Tooltip("可选的显示值，如 铁；与 label 组合显示为 材质: 铁")]
    public string value;

    [Tooltip("是否作为胶囊标签显示在背包卡片上")]
    public bool showInCard;
}

public enum WaterResponse
{
    Unspecified,
    Floats,
    Sinks
}

// Item data
[Serializable]
public sealed class AlchemyItem
{
    [Tooltip("物品的唯一 ID，供初始库存、配方和库存操作引用")]
    public string id;

    public BagKind kind;                        // 物品所属背包类型

    [Tooltip("名称显示模式下使用的物品名称")]
    public string name;                         // 物品名称 - 量杯 坩埚

    [Tooltip("实验设施卡片左侧显示的图标")]
    public Sprite icon;

    [Tooltip("实验设施卡片下方显示的说明")]
    public string description;

    [Tooltip("字段卡片上方显示的小字")]
    public string fieldLabel = "未知字段";       // 字段 使用

    [Tooltip("字段卡片上显示的符号，如 &&&&")]
    public string fieldText;                    // 字段 使用

    [Tooltip("用于天平判定。卡片直接显示大于 0 的重量值。")]
    public float weight;

    [Tooltip("宿主设施 ID。独立设施留空；需放入秤盘的物品填宿主设施 ID。")]
    public string hostFacilityId;

    [Tooltip("此物品也可放入的实验设施 ID")]
    public string[] additionalHostFacilityIds = Array.Empty<string>();

    [Tooltip("水池和水槽实验中该物品的浮沉结果")]
    public WaterResponse waterResponse;

    [Tooltip("背包卡片上的通用标签")]
    public List<ItemTag> tags = new List<ItemTag>();

    [Tooltip("是否可以无限使用")]
    public bool unlimited;

    internal bool IsStandaloneFacility =>
        kind == BagKind.Facility && string.IsNullOrWhiteSpace(hostFacilityId) &&
        (additionalHostFacilityIds == null || additionalHostFacilityIds.Length == 0);

    internal bool CanAttachToFacility(string facilityId) =>
        kind == BagKind.Facility && !string.IsNullOrWhiteSpace(facilityId) &&
        (string.Equals(hostFacilityId, facilityId, StringComparison.Ordinal) ||
         (additionalHostFacilityIds != null && Array.Exists(additionalHostFacilityIds,
             id => string.Equals(id, facilityId, StringComparison.Ordinal))));

    internal IEnumerable<string> HostFacilityIds
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(hostFacilityId))
                yield return hostFacilityId;
            if (additionalHostFacilityIds != null)
                foreach (var id in additionalHostFacilityIds)
                    yield return id;
        }
    }
}


// 一条初始库存记录，物品定义统一从目录读取
[Serializable]
public sealed class BagStartingItem
{
    public string itemId;
    [Min(1)] public int quantity = 1;       // 初始库存数量 1

    // 旧配置曾直接把物品定义存在初始库存里
    [SerializeField, HideInInspector] private string name;
    [SerializeField, HideInInspector] private string fieldLabel = "未知字段";
    [SerializeField, HideInInspector] private string fieldText;

    internal AlchemyItem ReadLegacyItem(BagKind kind, int bagIndex, int slotIndex)
    {
        if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(fieldText))
            return null;

        return new AlchemyItem
        {
            id = $"legacy:{bagIndex}:{slotIndex}",
            kind = kind,
            name = name,
            fieldLabel = fieldLabel,
            fieldText = fieldText
        };
    }
}

// 工作台槽位配置，配方引用的槽位 ID 可能和显示的 label 不同
[Serializable]
public sealed class WorkbenchSlotConfig
{
    [Tooltip("配方引用的槽位 ID，改名称或拖动排序时可以保留这个值")]
    public string id;               // eg: :"effect"
    public string label;            // eg: "效果". 外部中文显示
}

// 背包配置
[Serializable]
public sealed class BagConfig
{
    public BagKind kind;        // 背包类型
    public string label;        // 背包标签

    [Tooltip("背包的最少格数。初始物品超出时会增加格数")]
    [Min(1)] public int capacity = 5;

    public List<BagStartingItem> startingItems = new List<BagStartingItem>();       // 背包初始物品和数量

    [SerializeField] private BagItemDisplay itemDisplay;                // 背包物品卡片显示模式

    [SerializeField] private BagWorkbenchAccess workbenchAccess;        // 背包物品是否允许放入合成台 - Field 背包允许，其他背包禁止

    internal int SlotCount => Math.Max(capacity, startingItems.Count);

    // 如果设定为 ByBagKind，则读取 BagKind 来决定显示模式 - Field 背包显示字段标签和符号，其他背包显示物品名称
    internal bool ShowsFieldText => itemDisplay == BagItemDisplay.ByBagKind
        ? kind == BagKind.Field
        : itemDisplay == BagItemDisplay.FieldText;

    // 如果是 Field 背包，bool 为 true - 允许放入工作台
    internal bool AllowsWorkbench => workbenchAccess == BagWorkbenchAccess.ByBagKind
        ? kind == BagKind.Field
        : workbenchAccess == BagWorkbenchAccess.Allowed;
}


// 在 Inspector 中维护的启动配置，用于初始化背包和合成台
[CreateAssetMenu(menuName = "Alchemy/Demo Config")]
public sealed class AlchemyDemoConfig : ScriptableObject
{
    public AlchemyItem[] items = Array.Empty<AlchemyItem>();            // 初始物品配置

    public BagConfig[] bags = Array.Empty<BagConfig>();                 // 背包List配置 - 后续增加背包在此修改

    public WorkbenchSlotConfig[] workbench = Array.Empty<WorkbenchSlotConfig>();    // 工作台槽位List - 后续增加槽位在此修改

    public SmeltingRecipe[] recipes = Array.Empty<SmeltingRecipe>();        // 配方List配置 - 在 Array 中添加 SO 配置

    [Tooltip("成功熔炼时按实际扣除的工作台字段生成符咒效果。")]
    public SpellBuffRule[] buffRules = Array.Empty<SpellBuffRule>();

    [Tooltip("未匹配配方时加入符咒背包的产物 ID")]
    public string failedSpellId;

    [FormerlySerializedAs("workbenchSlots")]
    [SerializeField, HideInInspector] private string[] legacyWorkbenchSlots = Array.Empty<string>();

    [Tooltip("按背包列表顺序从 0 开始。-1 时优先打开字段背包")]
    [SerializeField, Min(-1)] private int defaultBagIndex = -1;

    // 装配入口统一校验：空规则列表有效，已填写的引用和数值必须完整。
    internal void Validate()
    {
        if (items == null)
            items = Array.Empty<AlchemyItem>();
        if (bags == null)
            bags = Array.Empty<BagConfig>();
        if (workbench == null)
            workbench = Array.Empty<WorkbenchSlotConfig>();
        if (recipes == null)
            recipes = Array.Empty<SmeltingRecipe>();
        if (buffRules == null)
            buffRules = Array.Empty<SpellBuffRule>();

        var slotIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in GetWorkbenchSlots())
            if (slot != null && !string.IsNullOrWhiteSpace(slot.id))
                slotIds.Add(slot.id);

        for (var i = 0; i < buffRules.Length; i++)
        {
            var rule = buffRules[i];
            if (rule == null)
                throw new InvalidOperationException($"Buff 规则 #{i + 1} 为空。");
            if (string.IsNullOrWhiteSpace(rule.slotId) || !slotIds.Contains(rule.slotId))
                throw new InvalidOperationException($"Buff 规则 #{i + 1} 引用了不存在的工作台槽位『{rule.slotId}』。");

            var field = Array.Find(items, item => item != null && item.id == rule.fieldItemId);
            if (field == null || field.kind != BagKind.Field)
                throw new InvalidOperationException($"Buff 规则 #{i + 1} 引用了不存在的字段物品『{rule.fieldItemId}』。");
            if (!Enum.IsDefined(typeof(SpellBuffType), rule.type))
                throw new InvalidOperationException($"Buff 规则 #{i + 1} 的类型无效。");
            if (rule.amountPerUnit <= 0f || rule.amountPerUnit > 1f)
                throw new InvalidOperationException($"Buff 规则 #{i + 1} 的每份数值必须在 (0, 1] 之间。");
            if (rule.target == 0)
                throw new InvalidOperationException($"Buff 规则 #{i + 1} 没有选择目标类别。");
        }

        if (!string.IsNullOrWhiteSpace(failedSpellId) &&
            Array.Find(items, item => item != null && item.id == failedSpellId)?.kind != BagKind.Spell)
            throw new InvalidOperationException($"失败符咒 ID『{failedSpellId}』必须是目录中的符咒物品。");
    }

    internal IReadOnlyList<WorkbenchSlotConfig> GetWorkbenchSlots()
    {
        if (workbench.Length > 0 || legacyWorkbenchSlots.Length == 0)
            return workbench;

        return Array.ConvertAll(legacyWorkbenchSlots, label => new WorkbenchSlotConfig { id = label, label = label });
    }

    internal int DefaultBagIndex
    {
        get
        {
            if (bags.Length == 0)
                return -1;

            if (defaultBagIndex >= 0 && defaultBagIndex < bags.Length)
                return defaultBagIndex;

            return Math.Max(0, Array.FindIndex(bags, bag => bag.kind == BagKind.Field));
        }
    }
}
