# Lab 放置布局修订计划

后续符咒词条、物品库存与工作台规则见[当前修订计划](unlimited-spell-plan.md)。

## 目标

玩家使用左右箭头在同一个 Lab 场景内切换**单放置框**和**三放置框**两种布局。首次进入 Lab 默认显示单框。Facilities/Heading 固定显示「实验设施」。参考图的左图为单框，另外两图展示三框布局放入不同器材后的效果。箭头的选项以布局为单位。

| 布局 | 空框与外观 | 放置规则 |
| --- | --- | --- |
| 单框 | 进入即显示一个居中的半透明白色框 | 接收实验设施背包中的任意物品，包含器材和样本，一次放一件。优先显示物品图标，缺图标时显示物品名称。 |
| 三框 | 进入即显示左、中、右三个半透明框。中间器材框用更大的轮廓和较清晰的边框区分。 | 中框接收已配置的独立器材，当前为天平和水槽。左右框在中框挂载前可见，挂载后接收与当前器材兼容的物品。每框一件，已占用时拒绝覆盖。 |

单框点击「完成」记录所放物品并清空。三框的完成判定由中框器材决定，沿用天平重量比较和水槽浮沉。保留目前的完成启用条件，单框有物品、三框有器材即可完成。完成、切换布局或离开 Lab 时归还有限物品。无限物品在背包中持续可用。操作记录保留至离开 Lab。

## 符咒生成与施放

本版交付一套可复用的符咒 Prefab、自制符咒图标和「变轻」Buff，接通从熔炼到施放的路径。实现提供 Inspector 配置入口，由用户填写正式的字段匹配、减重比例和目标范围。验证使用临时配置。

### 数据归属

| 数据 | 所有者 | 内容 |
| --- | --- | --- |
| Buff 规则定义 | `AlchemyDemoConfig` | 在 Inspector 配置工作台槽位 ID、字段物品 ID、Buff 类型、每份数值和目标类别。当前类型只有变轻，目标可选器材、样本或两者。 |
| 符咒 Buff 列表 | 熔炼产物的纯 C# 数据 | 由实际消耗的字段动态生成，随符咒库存保存。列表对调用方只读，背包和拖拽浮层的 Prefab 在绑定时读取同一份数据，切场景和重建卡片可恢复显示。 |
| 实验实例 | `LabSessionState` | 每次摆放各自创建，用目录物品初始化。实例保存本次摆放已施加的效果，计算出的当前重量供放置框和天平读取。完成、切换布局或离开 Lab 时销毁实例。背包显示的基础重量直接取 `AlchemyItem.weight`。 |

配置与运行时效果分开，沿用成熟系统中效果定义、运行时效果和目标属性的分工。Unity 的 ScriptableObject 负责可编辑定义，Prefab 负责可复用显示。 [Epic Gameplay Effects](https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine) · [Unity ScriptableObject](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/get-started/fundamental-unity-types/class-scriptable-object) · [Unity Prefabs](https://docs.unity.com/en-us/engine/6000.3/manual/working-with-gameobjects/prefabs)

### 生成管线

1. `SmeltingService` 沿用现有配方匹配，确定产物及各槽实际消耗的字段。成功匹配后，按槽位与字段 ID 匹配 Buff 规则，按「每份贡献 × 实际消耗数量」加入符咒的 Buff 列表。同槽里未扣除的余量留在工作台。无匹配配方时沿用失败符咒，其 Buff 列表为空。
2. 生成后的 Buff 列表按类型和目标类别汇总成稳定顺序。库存以「符咒物品 ID + 汇总后的 Buff」判定能否堆叠。效果不同的同名符咒各占一格，拖拽从实际库存格携带对应数据。扣材料和产物入包沿用一次提交，库存满时工作台材料保留。
3. 生成一个带自制透明图标的符咒 Prefab，复用现有卡片和拖拽样式。卡片绑定运行时数据，展示名称、数量和有效的 Buff 摘要。合成产物跨 Table／Lab 往返时由共享库存持有。

### 施放与计算

- Lab 允许从符咒背包拖到单框或三框内已经放置的器材或样本。按配置筛选适用的 Buff，符咒留在施放流程中，槽位仍由原目标占用。空框、无适用 Buff 或属性未变化时保留库存。
- 用一个纯 C# 计算入口处理变轻。同一目标上的有效减重比例累加，结果限制在 0 到 100% 之间。每次从实例的基础重量计算 `当前重量 = 基础重量 × (1 - 总减重比例)`，避免重复从已修改的重量计算。效果依照配置适用范围执行。
- 计算通过后，从实际拖出的格子扣一枚符咒，提交命中实例的变化并刷新槽位与记录。另一个同类实例保持各自的数据。回包或再次摆放时使用目录中的基础属性。
- 装配入口集中校验已填写规则的物品／槽位引用与数值。空规则列表有效。运行时只处理正常交互分支，变轻使用单一明确的计算规则。

## 实施顺序

1. **落地单框布局。** 将箭头选项改为有序的布局列表，标题恢复为固定文案。复用现有 uGUI 拖拽与共享背包，沿用 Lab 只拖取实验设施背包物品的权限。单框允许该背包中的器材和样本直接放入。有限物品复用原格保留和归还。
2. **落地三框布局。** 在 `Lab.unity` 一次性装配三个独立投放目标。外层面板只负责呈现，三个空框各自使用固定的半透明底图和命中区，物品图标与器材主体单独渲染。左右框在等待器材时保持可见。三个框的拖放规则统一交由 `LabSessionState` 按当前布局、槽位角色、占用状态和器材兼容性判断。
3. **按中框器材启动实验。** 将已有天平和水槽的主体图与判定从布局切换中移到器材配置，以器材 ID 绑定对应内容与规则。沿用 `hostFacilityId` 和 `additionalHostFacilityIds` 判断左右框准入。背包卡片从 `AlchemyItem.weight` 读取重量，天平读取秤盘实例的当前重量。新增同类器材通过注册 ID、主体与判定接入现有三框布局；新增布局可在 Inspector 增加有序条目和槽位绑定。场景装配时集中检查槽位和器材引用。
4. **接通符咒生成。** 实现 Buff 配置、熔炼产物、库存合并规则和符咒 Prefab，验证按实际消耗的字段累加、同名效果区分、跨场景读取和库存满时保留材料。
5. **接通变轻施放。** 让 Lab 拖拽层区分普通摆放与施放，运行计算管线并更新命中实例。称重与浮沉判定继续读取同一次摆放的实例数据。

## 验收

- 从 `Persistent` 进入 Lab。Facilities/Heading 在摆放前后均为「实验设施」。点击两侧箭头，循环只出现一框和三框。
- 在 `1200 × 760` 与 16:9 Game View 检查空框的半透明度、器材框区分度、实体图层和各框的射线命中。拖到面板空隙、错误槽位和占用槽位时均保留原库存。
- 单框分别验证直接放入天平、水槽和各类样本，字段卡片仍不可拖入。三框分别挂载天平和水槽，先验证两侧未挂载和宿主不匹配时拒绝放置，再验证合法样本的称重与浮沉结果。
- 用临时规则验证多个字段和多份消耗累加，额外留在槽位的字段不计入效果。同名不同 Buff 分格，同效果合并，库存满时保留字段，进入 Lab 后预览仍与产物一致。
- 在单框器材、中间器材框和左右物品框验证适用目标。可用同一种样本放两盘，施放只改变命中的一盘，天平采用当前重量。重复施放按同一基础值累加，到达减重上限后再次施放保留库存。空框、无效果、目标不符也保留库存。清理后重新放入同一物品，使用初始属性。
- 验证「完成」、空框切换、摆放后切换和 Lab／Table 往返。有限物品只归还一次，无限物品不扣减，Table 原有拖放与熔炼通过回归验证。

下文保留此前天平实现计划。本轮以以上布局、槽位与准入规则为准。

---

# Lab 实验设施拖拽与天平双槽位交互 — 执行计划（v2 冻结版）

> **编制：** Antigravity（主理架构师）  
> **状态：** 已合入 DSH 红队评审全部 3 项 Blocker 与 4 项 Non-Blocker 修订，待 DSH 最终复审签收后交由 Codex 落地。  
> **实施约束：** 严格遵守游戏模块边界与数据驱动原则；禁止过度防御编程（仅在启动/场景装配入口 Fail-Fast 抛 `InvalidOperationException`，业务拖拽与槽位代码不堆叠冗余兜底空判断）。

## 本轮追加的实验室功能

- 进入 Lab 默认选中天平。左右箭头按水池、水槽、天平的顺序双向循环。离开当前设施前清空样本并归还有限器材，操作记录保留至离开 Lab。
- 实验设施背包提供水槽、金属球和砝码。金属球和砝码的默认 `weight` 为 5 和 2，可在 `AlchemyDemoConfig.asset` 的 `Items` 中修改。用 `hostFacilityId` 和 `additionalHostFacilityIds` 配置可用设施。
- 水池可直接投入样本。水槽须先从背包拖入设施框，再将样本放入左右样本槽。点击「完成」根据各样本的 `waterResponse` 记录浮沉，并归还有限器材。轻箱默认浮起，金属球和砝码默认下沉。

---

## 1. 数据结构改动（Data Schema）

### 1.1 `AlchemyItem` 字段扩展（`Assets/Scripts/Data/AlchemyDemoConfig.cs`）
卡片直接读取 `AlchemyItem.weight`。正值显示为「重量」及对应数值，零值和负值隐藏。实验设施背包、普通物品卡片和拖拽浮层沿用同一条规则。`ItemTag` 继续提供其他标签。

在 `AlchemyItem` 类中新增以下字段：

```csharp
[Tooltip("物品重量，用于天平秤盘汇总与称重判定")]
public float weight;

[Tooltip("前置宿主设施 ID；空表示可独立放入实验室设施框，非空表示仅可放入对应已挂载设施的槽位")]
public string hostFacilityId;

[Tooltip("是否无限使用；true 表示操作时不从背包扣减、Reset 不触发回包；false 表示挂载时移出背包、Reset 时回包")]
public bool unlimited;
```

并补充只读辅助属性（避免业务层重复写字符串判空逻辑）：
- `internal bool IsStandaloneFacility => kind == BagKind.Facility && string.IsNullOrWhiteSpace(hostFacilityId);`
- `internal bool CanAttachToFacility(string facilityId) => kind == BagKind.Facility && !string.IsNullOrWhiteSpace(facilityId) && string.Equals(hostFacilityId, facilityId, StringComparison.Ordinal);`

### 1.2 `AlchemyDemoConfig.asset` 配置条目
1. **天平 `labScale`（已有条目更新）：**
   - `kind`: `BagKind.Facility` (`1`)
   - `name`: `"天平"`
   - `icon`: 替换为新生成的 `Assets/Resource/Alchemy/Lab/Scale_Icon.png`（替换当前占位的电脑图标 `Icon_PictoIcon_Pc.Png`）
   - `weight`: `0`
   - `hostFacilityId`: `""`
   - `unlimited`: `false`（有限器材，背包初始 `quantity: 1`，挂载时从背包移出，Reset 时真正回包）
2. **箱子（新增两个档位，均受 `labScale` 前置条件限制）：**
   - `light_box`：
     - `kind`: `BagKind.Facility` (`1`)
     - `name`: `"轻箱"`
     - `icon`: 新生成的 `Assets/Resource/Alchemy/Lab/Box_Light_Icon.png`
     - `description`: `"较轻的实验箱，需先放置天平后才可放入秤盘。"`
     - `weight`: `1`
     - `hostFacilityId`: `"labScale"`
     - `unlimited`: `true`（无限补给，拖入秤盘不扣减背包）
   - `heavy_box`：
     - `kind`: `BagKind.Facility` (`1`)
     - `name`: `"重箱"`
     - `icon`: 新生成的 `Assets/Resource/Alchemy/Lab/Box_Heavy_Icon.png`
     - `description`: `"较重的实验箱，需先放置天平后才可放入秤盘。"`
     - `weight`: `3`
     - `hostFacilityId`: `"labScale"`
     - `unlimited`: `true`（无限补给，拖入秤盘不扣减背包）
3. **`bags` 配置（`BagKind.Facility` 背包）：**
   - 保持 `workbenchAccess: 1`（`Blocked`，继续禁止进入 `Table` 合成台）。
   - `startingItems` 顺序：`labScale (quantity: 1)`、`light_box (quantity: 1)`、`heavy_box (quantity: 1)`。

### 1.3 启动期 Fail-Fast 校验边界
- 在 `InventoryState` 构造函数及 `LabUI.PrepareRoom` 仅做一次集中配置校验（不校验未入包的 `beaker` / `crucible` 视图映射，避免阻塞当前仅上线天平的 Demo）：
  - `LabUI` 装配的 `facilityViews` 不可为空、不可有重复 `FacilityId`；
  - `Facility` 背包中 `startingItems` 引用的每个 `AlchemyItem` 若设置了非空 `hostFacilityId`，该 `hostFacilityId` 必须存在于物品目录中且指向独立设施；否则直接抛出 `InvalidOperationException`。

---

## 2. 模块职责划分与状态唯一真源

> **核心裁决：** 新增纯 C# 模型 **`LabSessionState`**（隶属 `Lab` 场景，由 `LabUI` 持有并随 `Lab.unity` 卸载自动销毁）作为 **Lab 占用状态的唯一真源**。`InventoryState` 严格只管跨场景背包库存与进出包，绝不保存任何 `Lab` 设施或秤盘状态。

| 模块 / 脚本 | 职责边界 | 关键改动与接口签名 |
| :--- | :--- | :--- |
| **Lab 状态真源**<br>`Assets/Scripts/Inventory/LabSessionState.cs`（新增） | 仅维护当前 Lab 访问的设施挂载与双盘占用状态、执行重量判定，不触碰 UI 或日志文案 | - `public AlchemyItem ActiveFacility { get; private set; }` <br>- `public IReadOnlyList<AlchemyItem> PanItems { get; }`（固定长度 2，索引 `0`=左盘、`1`=右盘）<br>- `public bool CanMountFacility(AlchemyItem item)`<br>- `public bool TryMountFacility(AlchemyItem item)`<br>- `public bool CanPlaceInSlot(int slotIndex, AlchemyItem item)`<br>- `public bool TryPlaceInSlot(int slotIndex, AlchemyItem item)`<br>- `public ScaleComparisonResult EvaluateScale()`（返回 `Empty` / `LeftHeavier` / `RightHeavier` / `Balanced`，按 `Mathf.Approximately` 对左右盘 `weight` 求和比较）<br>- `public AlchemyItem ClearForReset()`（清空 `ActiveFacility` 与 `PanItems`，返回此前挂载的设施） |
| **背包库存真源**<br>`Assets/Scripts/Inventory/InventoryState.cs` | 维护跨场景背包格子与 `Table` 工作台状态，提供 Lab 有限器材出包与回包入口 | - 新增 `internal InventoryEntry GetDraggableItem(ItemSlot slot, RoomDragMode mode)`（或分离 `GetLabMovableItem(ItemSlot slot)`），使 `Table` 仅能拖 `AllowsWorkbench == true`，`Lab` 仅能拖 `item.kind == BagKind.Facility`，互不干扰。<br>- 新增 `internal bool TryTakeFacility(ItemSlot source, out AlchemyItem item)`：校验 `!entry.Item.unlimited`，从 `bags[source.Bag][source.Index]` 扣减 1，归零置 `null` 并触发 `Changed`。<br>- 回包复用既有 `public bool TryAdd(string itemId, int quantity = 1)`（天平原格为空时自动归位第一空槽并触发 `Changed`）。<br>- 无限箱子（`unlimited == true`）不调用 `TryTakeFacility` / `TryRemove`，只传 `AlchemyItem` 引用给 `LabSessionState`。 |
| **场景切换调度**<br>`Assets/Scripts/Managers/SceneLoader.cs` | 管理房间切出钩子 | 在 `SwitchRoom` 中于 `previousRoom.Present(false);` 之前调用 `previousRoom.Leave();`，确保 `LabUI` 在 `sharedInventory.Enter(targetRoom)` 打开 `Table` 背包前完成天平回包与 `Changed` 通知。 |
| **房间基类**<br>`Assets/Scripts/UI/RoomUI.cs` | 抽象房间拖拽权限与离开钩子 | - 将 `AllowsItemDrag` 扩展或拆分为 `internal virtual RoomDragMode DragMode => RoomDragMode.None;`（`None` / `Workbench` / `LabFacility`），`AlchemyUI` 返回 `Workbench`，`LabUI` 返回 `LabFacility`。<br>- 新增 `internal virtual void Leave() { }`。 |
| **拖拽与卡片**<br>`ItemDragUI.cs`<br>`ItemCardUI.cs`<br>`FacilitySlotUI.cs`<br>`SlotPanelUI.cs` | 统一由 `ItemDragUI` 驱动背包拖拽与外部投放协调 | - `SlotPanelUI.BindFacilitySlot` 向 `FacilitySlotUI` 传入 `Drag` 与 `address`。<br>- `FacilitySlotUI` 实现 `IBeginDragHandler`、`IDragHandler`、`IEndDragHandler`（对齐 `ItemSlotUI`：拖不起或 `DragMode != LabFacility` 时透传给父级 `ScrollRect`）。<br>- `ItemDragUI` 维护当前拖拽的 `InventoryEntry` 与 `ItemSlot source`，对外提供 `internal InventoryEntry CurrentEntry` 与 `internal void CompleteExternalDrop(PointerEventData eventData)`（供 `Lab` 目标在接收后结束拖拽）。<br>- `ItemCardUI.Display` 当 `entry.Item.kind == BagKind.Facility` 时隐藏 `stackSize`（默认不显示数量）；若在 `Item Slot.prefab` 增加可选 `icon` 展示或保留卡片名称显示，均确保拖拽态不显示数字 `"1"`。 |
| **实验室协调器**<br>`Assets/Scripts/UI/LabUI.cs` | 串联 `InventoryState`、`LabSessionState`、`LabFacilityView`、`LabStatusUI` 与 `Complete` 按钮 | - 持有 `private LabSessionState labState;` 与 `[SerializeField] private LabFacilityView[] facilityViews;`（**场景装配索引**；后续加第二个设施时再迁回 `AlchemyDemoConfig.FacilityViewEntry` 映射）。<br>- `PrepareRoom`：校验引用、创建 `labState`、注册按钮与拖拽回调、全部 `facilityViews` 复位隐藏、`Complete.interactable = false`、`status.ResetVisit()`。<br>- `TryMountFacility(ItemSlot source, InventoryEntry entry)`：校验 `labState.CanMountFacility`，若 `!entry.Item.unlimited` 先 `inventory.TryTakeFacility`，再 `labState.TryMountFacility`，显示对应 `LabFacilityView`、启用 `Complete.interactable = true`、记录 `"放置了一个『{entry.Item.name}』"`。<br>- `TryPlaceInPan(int slotIndex, InventoryEntry entry)`：校验 `labState.CanPlaceInSlot`，更新 `LabScaleView` 对应盘图标、记录 `"在{slotLabel}放入了『{entry.Item.name}』"`（不扣减箱子）。<br>- `OnCompleteClicked()`：`drag.Cancel()` -> `labState.EvaluateScale()` 写入判定日志（`判定：左侧更重` / `右侧更重` / `两侧平衡` / `两侧为空`）-> `ResetLab()`。<br>- `Leave()`：调用同一个幂等 `ResetLab()`（天平回包、隐藏视图、清空秤盘、禁用 `Complete`）。 |
| **天平视图与槽位**<br>`LabFacilityView.cs`<br>`LabScaleView.cs`<br>`LabPanSlotUI.cs`<br>`LabFacilityDropZone.cs`（新增） | 负责场景 UI 呈现与 Unity Drop 事件转发 | - `LabFacilityView`（抽象基类）：`string FacilityId`、`Show()`、`ResetView()`。<br>- `LabScaleView : LabFacilityView`：控制 `LabScale UI` 显隐、维护 `LabPanSlotUI[2]` 刷新与重置。<br>- `LabFacilityDropZone`：挂于 `Facility Slot Center`，实现 `IDropHandler`，转发到 `LabUI.TryMountFacility`。<br>- `LabPanSlotUI`：分别挂于 `Left Slot`（`slotIndex=0, label="左盘"`）与 `Right Slot`（`slotIndex=1, label="右盘"`），实现 `IDropHandler`，转发到 `LabUI.TryPlaceInPan`。 |
| **操作记录**<br>`Assets/Scripts/UI/LabStatusUI.cs` | 记录并滚动展示本次访问全部操作 | **取消 `RecentOperationLimit = 12` 截断限制**（改为 `List<string>` 完整保留本次访问所有记录，切换回 `Table` 时随场景卸载与下次 `ResetVisit()` 清空）；保留现有 `LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content); scroll.StopMovement(); scroll.verticalNormalizedPosition = 0;`（暂不预设 `Canvas.ForceUpdateCanvases()`，仅在实测置底异常时按需补充）。 |

---

## 3. UI 绑定关系与 `LabScale UI` 层级对接（`Assets/Scenes/Lab.unity`）

以下均基于 `Lab.unity` 现有 Hierarchy：

1. **`Lab UI`（Root，`LabUI`）**
   - `status` -> `Operation Log` (`LabStatusUI`)
   - `facilityDropZone` -> `Lab Frame/Facilities/Facility Slot Center` (`LabFacilityDropZone`)
   - `completeButton` -> `Lab Frame/Facilities/Complete` (`Button`)
   - `facilityViews` -> `[Lab Frame/Facilities/Facility Slot Center/LabScale UI (LabScaleView)]`
2. **`Facility Slot Center`**
   - **`Image.m_RaycastTarget` 改为 `1`**，使空设施框区域可接收 `IDropHandler`。
   - 挂载 `LabFacilityDropZone`。
3. **`Facility Slot Center/LabScale UI`（`LabScaleView`）**
   - `facilityId = "labScale"`。
   - `PrepareRoom` 时由 `LabUI` 统一调用 `ResetView()` 隐藏（`SetActive(false)`）；`Waterpool UI` 保持未激活状态。
   - 子节点绑定：
     - `Left Slot`：`Image.m_RaycastTarget = 1`，挂载 `LabPanSlotUI`（`slotIndex = 0`, `slotLabel = "左盘"`）；需持有用于显示放入箱子的 `Image` 引用（直接设置 `sprite` 并在空盘时还原默认底图/清空高亮）。
     - `Right Slot`：`Image.m_RaycastTarget = 1`，挂载 `LabPanSlotUI`（`slotIndex = 1`, `slotLabel = "右盘"`）。
     - **`Mid Slot`：`Image.m_RaycastTarget` 改为 `0`**，防止中间装饰/占位节点拦截拖拽射线。
     - **`Lab Scale`：补充 `Image` 组件**（`raycastTarget = false`, `PreserveAspect = true`），赋予 `Scale_Body.png` 作为天平主体视觉。
4. **`Facilities/Complete`**
   - 初始 `m_Interactable = 0`；挂载天平后变为 `true`；点击后判定并 Reset 恢复 `false`。
5. **`Operation Log` (`LabStatusUI`)**
   - 沿用现有 `ScrollRect` + `Operation Viewport` (`RectMask2D`) + `Messages` (`TMP_Text` + `ContentSizeFitter`)，取消 12 条上限。

---

## 4. 资源准备步骤（Codex 执行）

在 `Assets/Resource/Alchemy/Lab/` 目录生成统一炼金扁平风、透明背景 2D PNG 资源（**全部独立生成，不复用无关图标**），导入设置均设为 `Texture Type = Sprite (2D and UI)`、`Mesh Type = Full Rect`：

1. **`Scale_Icon.png`**（256×256）：天平背包图标 -> 绑定至 `AlchemyDemoConfig.asset` 的 `labScale.icon`。
2. **`Scale_Body.png`**（适配 `LabScale UI` 宽幅比例，如 512×256）：天平机身+横梁主体图 -> 绑定至 `Lab.unity` 中 `LabScale UI/Lab Scale` 的 `Image.sprite`，对齐左右盘位置。
3. **`Box_Light_Icon.png`**（256×256）：浅色轻质实验箱图标 -> 绑定至 `light_box.icon`（同时用于秤盘内展示）。
4. **`Box_Heavy_Icon.png`**（256×256）：深色重质实验箱图标（如金属包边） -> 绑定至 `heavy_box.icon`（同时用于秤盘内展示）。

---

## 5. 可执行验证标准（Acceptance & Test Cases）

Codex 须在代码编译通过后，于 Unity Editor（含从 `Persistent` 启动的 Play Mode）逐项验证以下全部用例且 Console 零 Error/Warning：

1. **拖拽隔离与默认不显示数量：**
   - 进入 `Lab` 默认打开“实验设施”页，天平与两个箱子卡片**均不显示数量**；拖拽过程中浮层亦**不显示数量**；在背包空处/非合法拖拽场景可正常滚动。
   - 在 `Table` 切到“实验设施”页时无法拖起任何设施或箱子；`Field` 物品拖拽与炼金合成无回归。
2. **数据驱动前置条件与非消耗：**
   - 未放天平时，将 `轻箱` 或 `重箱` 拖入 `Facility Slot Center`：**拒绝放置**，不激活 `LabScale UI`，不写操作记录。
   - 拖入 `天平`：`LabScale UI` 显示、`Complete` 变为可点、日志追加 `"放置了一个『天平』"`、**实验设施背包中的天平卡片消失**；再次向 `Facility Slot Center` 拖入无效（已被占用）。
   - 将箱子拖入 `Left Slot` / `Right Slot`：对应盘显示箱子图标、日志追加放入记录、**背包中箱子卡片保留不消失**；已占用的单盘再拖入新箱子时拒绝覆盖。
3. **Click `Complete` 最小称重判定 + Reset（必测三类基线 + 差异重）：**
   - **仅天平无箱子**：点 `Complete` -> 日志追加 `"判定：两侧为空"` -> `LabScale UI` 隐藏、天平回到实验设施背包（仅 1 张）、`Complete` 禁用、日志保留。
   - **仅左盘有箱子**：放天平 -> 左盘放 `轻箱` -> 点 `Complete` -> 日志追加 `"判定：左侧更重"` -> Reset。
   - **两盘同重**：放天平 -> 左右盘各放 `轻箱` -> 点 `Complete` -> 日志追加 `"判定：两侧平衡"` -> Reset。
   - **两盘异重**：放天平 -> 左盘放 `轻箱`(1)、右盘放 `重箱`(3) -> 点 `Complete` -> 日志追加 `"判定：右侧更重"` -> Reset。
4. **多条操作记录滚动与切换工作台清理：**
   - 连续执行超过 12 条操作（验证无 12 条截断，所有操作均保留且超过 `Operation Viewport` 高度后可滚动及置底显示）。
   - 挂载天平与箱子后直接点击 `TableTransfer` 切回 `Table`，再切回 `Lab`：`LabScale UI` 处于隐藏状态、天平已回到实验设施背包、`Operation Log` 恢复为 `"暂无操作"`。
