# Lab 单框/三框与符咒变轻验证记录

- Unity: 6000.3.28f1 (8f082d2fe476)
- 真实工程未被抢占；以下 Play Mode 与截图来自同一份最终 Assets 的隔离副本。
- Play Mode 测试副本：`/tmp/HOSDP_VERIFY`
- 视觉构建副本：`/tmp/HOSDP_VISUAL`
- 测试入口：`TaskPlayModeSmoke.Run` → `TaskAutopilot`（仅存在于隔离副本）
- 截图构建：`/tmp/HOSDP_BUILD/HOSDP_DEMO.app`，从 Persistent 启动。

## 结果

- Play Mode 自动检查：129 项通过，0 失败（`playmode-autopilot.log`）。
- 1200×760 独立开发包：19 项检查通过（`capture_1200x760.txt`）。
- 1280×720（16:9）独立开发包：19 项检查通过（`capture_1280x720.txt`）。
- 真实工程 C# 编译：`dotnet build Assembly-CSharp.csproj`，0 error / 0 warning。
- 隔离副本 Unity batchmode 编译与场景/预制体构建：0 error（`lab-scene-build.log`、`player-build.log`）。

## 截图

- `screenshots/1200x760/01_single_empty_*.png`：默认单框空态
- `screenshots/1200x760/02_triple_empty_*.png`：三框空态
- `screenshots/1200x760/03_triple_scale_*.png`：三框挂载天平并放入轻箱/砝码
- `screenshots/1200x760/04_single_filled_*.png`：单框放入轻箱
- `screenshots/1200x760/05_spell_bag_*.png`：符咒背包卡片（图标、数量、Buff 摘要）
- `screenshots/1280x720/*`：同上的 16:9 版本

## 说明

Play Mode 使用内存中的临时 Buff 规则（未写入正式 `AlchemyDemoConfig.asset`）。正式规则保留为空，由用户在 Inspector 填写。

真实工程仍由用户已打开的 Unity 实例持有；本任务未关闭/重启它。若该实例仍显示旧的编译结果，聚焦编辑器触发一次自动刷新即可重编译。

## 真实编辑器旧场景修复

真实 Unity 实例在外部替换 `Lab.unity` 后仍持有替换前的场景内存，导致首次 Play 时出现 6 条旧脚本缺失和 `LabUI.PrepareRoom` 空引用。磁盘上的 `Lab.unity` 本身已是最新版本（哈希与 Play Mode 测试副本一致）。

已用 `open -a Unity .../Assets/Scenes/Lab.unity` 让该实例重新从磁盘打开 Lab 场景，确认标题为 `Lab`、层级为新的「实验设施 / Single Layout / Triple Layout」结构；场景内用户脚本 GUID 全部能解析到 `.meta`，真实 `Assembly-CSharp.dll` 中也已包含 `LabDropTarget`、`LabEquipmentView`、`LabItemInstance` 和 `LabUI.singleLayout/equipmentViews`。Console 中旧错误属于重新加载前的历史记录。

## 多场景打开导致的 Light2D/活动场景错误修复

真实编辑器当时同时打开了 `Table` 与 `Persistent`，`Table` 已处于活动状态。`SceneLoader` 仍对 `Table` 再执行一次 additive load，导致场景内出现两个 Global Light 2D，并在重复场景上调用 `SetActiveScene` 失败。

已在 [SceneLoader.cs](../../Assets/Scripts/Managers/SceneLoader.cs) 中改为：目标场景已加载时直接复用，不再重复加载；仅在需要时设置活动场景；只有本次新加载的目标在准备失败时才卸载。用「Persistent + 预先加载 Table」的多场景 Play Mode 复测 129 项全部通过（`playmode-multiscene.log`），Console 无重复 Global Light 错误。另以真实编辑器相同的「Table 预先加载且为活动场景」状态做了启动冒烟测试：`TASK_STARTUP_OK scene=Table globals=1 installed=True`（`startup-table-active.log`）。
