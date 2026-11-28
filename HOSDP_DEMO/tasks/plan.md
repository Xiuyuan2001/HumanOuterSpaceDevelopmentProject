# Unity 多场景实施计划

Table 与共享背包本轮以[长按合成、字段猜测与符咒解密显示计划](table-knowledge-plan.md)为准，实施任务见[任务清单](todo.md)第 8 节。

Lab 当前交互以[符咒框与长按完成计划](lab-spell-slots-plan.md)为准，实施任务见[任务清单](todo.md)第 7 节。

本轮以[无限物品、工作台单字段与符咒词条](unlimited-spell-plan.md)为准，任务与验收见[任务清单](todo.md)第 6 节。

Lab 后续以[放置布局修订计划](lab-scale-plan.md)为准，实施任务见[任务清单](todo.md)的第 5 节。

## 目标与验收

从 `Persistent` 启动后默认进入工作台，通过界面按钮在 `Table` 与 `Lab` 之间切换。两边使用同一份背包界面和库存，每次进入工作台打开「字段背包」，每次进入实验室打开「实验设施」，随后可以手动切换标签。切换前已放到工作台上的材料和已入包的符咒都能在往返后找回。

实验室以参考图为布局依据。左上显示设施摆放区，左下显示操作反馈，右侧显示共享背包，右上提供「工作台 →」入口。第一版设施区使用三个空槽和禁用的「完成」按钮。状态窗口进入 Lab 时显示「暂无操作」，可按发生顺序显示本次访问的最近操作。使用「已放置『天平』」「加入了『未知的符咒』」验证显示，示例通过编辑器预览或测试调用注入。设施拖入、实验结算及符咒使用由后续玩法接入。

## 场景与 UI 归属

| 场景 | 持有内容 |
| --- | --- |
| `Persistent` | `AlchemySession`、配置与唯一的 `InventoryState`，轻量 `SceneLoader`，共享背包、拖拽层、全局输入与相机。 |
| `Table` | 现有工作台、熔炼按钮及本地反馈、前往实验室的入口。工作台在装配时接入共享库存和拖拽组件，熔炼服务由 Table 使用同一配置和库存创建。 |
| `Lab` | 实验设施槽位、状态窗口、返回工作台的入口。状态窗口提供显示操作结果的入口，消息由未来的 Lab 操作在成功后传入。 |

沿用 uGUI、TextMeshPro、Input System 和现有卡片预制体。把 Table 的完整背包面板提为预制体，在 Persistent Canvas 实例化一次。两个房间保留各自的场景 Canvas，统一参考分辨率 `1200 × 760`，由 Persistent 根据当前房间设置背包布局，尽量沿用 Table 原有位置并匹配 Lab 右栏。在 Persistent 集中配置一套 `EventSystem`、`InputSystemUIInputModule` 和相机，以 Table 现有输入和显示配置为迁移基准。通过 Canvas 排序、可接收射线区域和拖拽卡片的射线设置，确保背包、房间按钮、工作台槽位均可交互。

复用 `InventoryUI` 和 `ItemDragUI`，在常驻层各初始化一次。共享背包刷新和 Table 局部刷新分别订阅 `InventoryState.Changed`，随各自生命周期退订。默认页由房间提供 `BagKind.Field` 或 `BagKind.Facility`，用种类查找索引，分类缺失则走现有配置回退，无分类时显示空面板。进入 Lab 时只开放背包浏览与标签切换，回到 Table 时恢复现有的字段拖放与回包。保留 `InventoryState` 中现有的工作台格子及其回包保留位，离开 Table 只卸载视图。继续用 `UIManager` 做视图显隐，由各场景的入口组件负责显式装配。

## 场景切换

1. 将 `Persistent`、`Table`、`Lab` 注册到 Unity 构建场景列表，以 Persistent 为首场景。会话和共享 UI 准备好以后，`SceneLoader` 以 `LoadSceneAsync(..., LoadSceneMode.Additive)` 打开 Table。
2. Table 复用已有的 `LabTransfer`，Lab 的返程按钮走同一个入口。加载期间拒绝重复请求，暂停相关输入并取消进行中的拖拽。
3. 保留原房间直至目标场景加载并通过装配检查。目标房间的展示根在交接前保持关闭。检查通过后用 `SetActiveScene` 指定新活动场景，切换房间界面、背包布局及默认页，再对旧场景调用 `UnloadSceneAsync`。等卸载收尾后恢复输入。
4. 若目标加载或装配失败，清理已部分加载的目标，保留原房间及原背包标签，解除输入锁并反馈失败。首屏加载失败时由 Persistent 提供反馈和重试入口。

Additive 加载保留已打开的 Persistent。`SetActiveScene` 决定默认实例化归属和场景光照设置，界面是否显示由房间根的显隐控制。 [Unity LoadSceneAsync](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/scenemanagement/scenemanager/loadsceneasync) · [Unity SetActiveScene](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/scenemanagement/scenemanager/setactivescene) · [Unity UnloadSceneAsync](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/scenemanagement/scenemanager/unloadsceneasync)

## 仓库现状与预览

- 三个场景文件已存在，当前构建列表只启用了 Table。Persistent 和 Lab 目前各自只有相机。实际工程中尚无 `SceneLoader`，Table 的 `LabTransfer` 已有按钮但未绑定回调。
- [多场景会话草案](../docs/decisions/0002-multi-scene-session.md)记录的是每房间各实例化背包并采用单场景加载。实现首段同步更新该决策，记录 Persistent 常驻单一 UI 实例与异步 Additive 的选择。
- 编辑器运行验证从 Persistent 开始，再使用游戏内按钮切换。迁移时检查 `AlchemyLayoutEditor` 的「Sync Scene Layout From Config」入口，让工作台和共享背包仍可在编辑模式依据配置预览，不访问运行中的会话。

## 验证

用项目指定的 Unity `6000.3.28f1` 打开工程。每阶段按[任务清单](todo.md)做 Play Mode 检查，最后从 Build Profiles 构建一个桌面开发包并从包内验证启动和往返。在 `1200 × 760` 和常见的 16:9 Game View 下检查界面、中文换行和点击位置。构建与运行验证列入实施阶段。

## 实现约束

- **避免过度防御性编程。** 必需的 Inspector 引用在场景装配入口集中检查，配置错误给出明确提示，业务代码直接使用校验过的引用。运行时保护集中在场景切换边界，处理重复点击、拖拽取消和加载失败恢复。
