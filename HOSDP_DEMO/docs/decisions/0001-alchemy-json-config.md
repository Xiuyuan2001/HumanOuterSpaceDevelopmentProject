# AlchemyDemo 的 JSON 集中配置方案

状态为拟实施。

## 背景

[AlchemyDemoConfig.asset](../../Assets/Scripts/Data/AlchemyDemoConfig.asset) 直接保存物品、背包和工作台槽位，通过资产引用关联配方。查看一条完整配方需要再打开独立的 `SmeltingRecipe` 资产。这个方案要实现类似 Lua `table` 的编辑体验，让人可以在一份文本里搜索和复制配方、批量调整内容，并在 Git diff 中看到具体改了哪些值。

## 决策

用一份 UTF-8 的 `alchemy.json` 作为炼金玩法配置的唯一手工编辑源。建议放在 Unity 项目根目录的 `Config/alchemy.json`。由 Unity 编辑器导入并校验，再更新现有 `AlchemyDemoConfig.asset` 和主配置引用的配方资产。生成资产随项目提交，后续修改从 JSON 进入。

`alchemy.json` → Unity 编辑器导入与校验 → `AlchemyDemoConfig.asset` → `AlchemySession` 和场景预览

更新现有主资产时保留其 GUID，场景可以沿用当前绑定。游戏启动时，[AlchemySession](../../Assets/Scripts/Managers/AlchemySession.cs) 继续用这份资产初始化库存和合成服务，场景预览也使用同一配置。配方匹配和库存结算继续由 C# 执行。

## 数据结构

| JSON 字段 | 内容 |
| --- | --- |
| `items` | 物品 ID、名称、所属背包类型、设施卡片使用的图标与说明，及字段卡片显示内容 |
| `bags` | 背包类型、标签、容量、显示模式、工作台权限及初始库存。库存条目引用物品 ID 并记录数量 |
| `workbench` | 工作台槽位的 ID 和显示标签，数组顺序决定布局顺序 |
| `recipes` | 配方 ID、材料、目标槽位、产物和数量，数组顺序决定匹配优先级 |
| `failedSpellId`、`defaultBagIndex` | 未匹配时的产物 ID 和默认打开的背包索引 |

物品和槽位通过稳定 ID 关联，名称和标签可以独立修改。背包类型等枚举在 JSON 中使用可读名称，由导入器转换为 C# 枚举。下面是当前变轻符咒配方移入 `recipes` 后的示例片段。

```json
{
  "recipes": [
    {
      "id": "lightness_spell_recipe",
      "ingredients": [
        { "slotId": "effect", "itemId": "lightness_field", "quantity": 1 },
        { "slotId": "trigger", "itemId": "strength_field", "quantity": 1 }
      ],
      "resultItemId": "lightness_spell",
      "resultQuantity": 1
    }
  ]
}
```

## 导入流程

1. 在 Unity 编辑器执行导入，先把整份 JSON 解析成强类型记录。
2. 整批检查必填字段、枚举值、重复 ID、数量范围、物品和槽位引用。额外检查初始物品所属背包、同一配方内重复槽位、合成产物是否属于符咒背包，以及默认背包索引是否有效。`-1` 沿用现有的自动选择行为。
3. 校验失败时报告字段路径，例如 `recipes[0].ingredients[1].itemId`，并保留上一次成功生成的配置。
4. 校验通过后，按配方 ID 更新或创建配方资产，并按 JSON 中的顺序更新主配置中的配方引用。同一份 JSON 重复导入时复用已有资产。

首次迁移沿用现有背包和槽位的顺序，以保持布局和默认页签。配方也按现有顺序导出，因为合成服务采用首个匹配的配方。

## 取舍

在一个 `ScriptableObject` 中内嵌所有配方，也能实现集中编辑，并且省去导入流程。选择 JSON 是因为本项目更看重文本编辑、批量操作和 Git diff。相应的维护成本是一套导入与校验逻辑，以及每次改表后更新生成资产。
