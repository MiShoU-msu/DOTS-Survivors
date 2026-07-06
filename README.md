# DOTSProject

基于 Unity DOTS 的 Survivors-like 示例工程。项目资源与原始教程来源于 [The Multiplayer Group Survivors Tutorial](https://tmg.kit.com/survivors-tutorial)，本仓库在原始工程基础上重构了 UI、资源加载、数据配置与 DOTS 战斗系统。

## 项目概览

本项目保留原始工程的基础玩法与美术资源，并在此之上增加了：

- UI 层 Lua 化：C# 负责 Unity 组件绑定，Lua 负责 UI Presenter、事件分发、命令调度和场景切换逻辑。
- Addressables 全流程：Lua 脚本、配置目录、材质等资源进入 Addressables Group，并通过统一加载/释放管理器访问。
- Lua 运行时框架：基于 XLua，包含模块注册、UIEvent、GameEvent、CommandRegistry、Lua 与 ECS 双向桥接。
- DOTS 属性系统：AttributeSet、AttributeModifier、AttributeAggregateSystem，用配置驱动基础属性和运行时修正。
- Damage Pipeline：以可配置步骤描述伤害计算，并支持 Patch 动态增删改计算步骤。
- Buff 系统：支持属性修正、伤害链 Patch、周期伤害/治疗、控制状态、触发型 Buff。
- 多武器统一管理：玩家持有 `WeaponData` Buffer，所有武器通过统一配置、统一冷却、统一发射系统执行。
- 敌人统一管理：敌人生成器持有 `EnemyData` Buffer，敌人类型、分类、生成频率和预制体注册统一配置。
- Job/Burst 优化：移动、攻击、生成、伤害执行、Buff、属性聚合等高频逻辑改为 `IJobEntity`/`ISystem` 并行执行。
- 数据配置化：武器、敌人、属性、Buff、Damage Pipeline、Patch 等数据通过 ScriptableObject 配置，再转换为 DOTS Runtime 数据或 Blob。

## 环境

- Unity: `2022.3.17f1c1`
- Render Pipeline: URP `14.0.9`
- DOTS: Entities `1.3.10`, Entities Graphics `1.4.8`, Unity Physics `1.3.10`
- Addressables: `1.21.21`
- Input System: `1.7.0`
- XLua: 位于 `Assets/XLua`，插件二进制位于 `Assets/Plugins`

## 快速运行

1. 使用 Unity `2022.3.17f1c1` 或兼容的 2022.3 LTS 打开项目。
2. 打开 `Assets/Scenes/BootScene.unity`。
3. 确认 Addressables Group 中存在 `Lua`、`GameData`、`Material`。
4. 在 Editor 下直接 Play，`BootScene` 会完成初始化并加载 `TitleScene`。

启用的场景顺序为：

| Build Index | Scene |
| --- | --- |
| 0 | `Assets/Scenes/TitleScene.unity` |
| 1 | `Assets/Scenes/MoonLevel.unity` |
| 2 | `Assets/Scenes/BootScene.unity` |

> 建议从 `BootScene` 运行。`BootStrap` 会先初始化配置目录、Lua 环境和 GameLauncher，再进入标题场景。

## 目录结构

```text
Assets/
  AddressableAssetsData/       Addressables 配置、Group、Profile
  Art/                         原始教程美术、材质、字体、Shader
  GameData/                    ScriptableObject 配置资产
    Attribute/
    Buff/
    DamagePipeline/
    Enemy/
    Weapon/
  Prefabs/                     玩家、敌人、宝石、弹体等预制体
  Scenes/                      Boot、Title、MoonLevel 场景
  Scripts/
    BootStrap/                 启动与配置目录加载
    Common/                    Addressables、Lua、ECS 桥接、单例工具
    CommandFactory/            Lua -> ECS 命令工厂
    DOTS/
      Authoring/               Baker/Authoring 入口
      Model/                   ECS Component、Buffer、Tag、Blob 数据结构
      System/                  DOTS 系统与 Job
    Editor/                    Addressables/Lua 编辑器工具
    GameData/                  ScriptableObject 类型与 RuntimeStore
    Lua/                       Lua 应用、命令、UI Presenter、系统模块
    UI/                        C# UI Panel 绑定层
  XLua/                        XLua 插件、示例与文档
Packages/
ProjectSettings/
```

## 启动流程

```text
BootScene
  -> BootStrap.Start()
     -> 注册 Lua 可查询的 ECS Tag 类型
     -> 创建 CatalogAddressablesBootStrap 对象
        -> 加载 AttributeSet / DamagePipeline / Patch / Buff / Weapon / Enemy Catalog
        -> 创建对应的 ECS Ready Singleton
     -> LuaManager.Initialize()
        -> 通过 Addressables 加载 label 为 Lua 的 TextAsset
        -> 注册 XLua CustomLoader
     -> require("App/GameApp").Init()
        -> 注册 Lua 事件和命令
     -> 创建 GameLauncher
        -> 每帧驱动 Lua GC Tick
     -> 加载 TitleScene
```

核心入口：

- `Assets/Scripts/BootStrap/BootStrap.cs`
- `Assets/Scripts/Common/LuaManager.cs`
- `Assets/Scripts/Lua/App/GameApp.lua.txt`
- `Assets/Scripts/BootStrap/CatalogAddressablesBootStrap.cs`

## Lua UI 架构

C# UI 层只负责 Unity 对象引用和按钮绑定，具体业务逻辑在 Lua Presenter 与 Command 中完成。

```text
Button / C# UI Controller
  -> UIPanel.DispatchUI(...)
  -> LuaManager.DispatchUIEvent(...)
  -> Lua UIEvent
  -> Lua GameEvent
  -> CommandRegistry
  -> Lua Command
  -> SceneSystem 或 ECSSystem
```

主要文件：

- `Assets/Scripts/UI/UIPanel.cs`
- `Assets/Scripts/UI/MainMenuController.cs`
- `Assets/Scripts/UI/GameUIController.cs`
- `Assets/Scripts/Lua/UI/MainMenu/MainMenuPresenter.lua.txt`
- `Assets/Scripts/Lua/UI/Game/GameUIPresenter.lua.txt`
- `Assets/Scripts/Lua/Framework/UIEvent.lua.txt`
- `Assets/Scripts/Lua/Framework/GameEvent.lua.txt`
- `Assets/Scripts/Lua/Framework/CommandRegistry.lua.txt`
- `Assets/Scripts/Lua/Command/*.lua.txt`

ECS 到 Lua UI 的回传通过 `ECSModelBridge.DispatchGameEvent` 完成，例如：

- 宝石数量变化：`ECSGemCountChanged`
- 玩家死亡：`ECSPlayerDead`

## Addressables 流程

项目使用 `AddressablesManager` 做统一加载、缓存和引用计数管理。

支持能力：

- 单资源加载与释放：`LoadAsync<T>(string name)` / `Release<T>(string name)`
- 多 Key 批量加载：`LoadAsync<T>(IEnumerable<string> names, ...)`
- 按地址返回字典：`LoadAssetsWithAddressAsync<T>(...)`
- 统一清理：`Clear()`

已配置的主要 Group：

| Group | 内容 | 关键地址/标签 |
| --- | --- | --- |
| `Lua` | Lua 脚本文本 | 地址形如 `Lua/App/GameApp`，标签 `Lua` |
| `GameData` | 各类配置 Catalog | `AttributeSetCatalog`、`DamagePipelineCatalog`、`DamagePipelinePatchCatalog`、`BuffCatalog`、`WeaponConfigCatalog`、`EnemyConfigCatalog`，标签 `DataCatalog` |
| `Material` | 材质资源 | `PlasmaBlast`、`AlienMaterial`、`ReaperAlienMaterial` 等，标签 `Material` |

编辑器工具：

- `Tools/Lua/Refresh Address`
  - 扫描包含 `/Lua/` 的资源。
  - 将地址规范化为 `Lua/...`。
  - 添加 `Lua` label。
- `Tools/Addressables/Collect To Default Group`
  - 扫描 `Assets/Scripts/Lua`。
  - 将未加入 Addressables 的 Lua 文件加入默认 Group。

相关文件：

- `Assets/Scripts/Common/AddressablesManager.cs`
- `Assets/Scripts/Common/LuaAddressablesManager.cs`
- `Assets/Scripts/Editor/LuaAddressGenerator.cs`
- `Assets/Scripts/Editor/AddressablesAutoCollector.cs`

## 数据配置化

所有核心战斗数据都通过 ScriptableObject 配置，再在运行时转换为 ECS 数据。

| 配置类型 | 资源目录 | 运行时入口 |
| --- | --- | --- |
| 属性 | `Assets/GameData/Attribute` | `AttributeSetRuntimeStore` |
| 伤害流水线 | `Assets/GameData/DamagePipeline/DamagePipelineConfigs` | `DamagePipelineRuntimeStore` |
| 伤害流水线 Patch | `Assets/GameData/DamagePipeline/DamagePipelinePatchConfigs` | `DamagePipelinePatchRuntimeStore` |
| Buff | `Assets/GameData/Buff` | `BuffRuntimeStore` |
| 武器 | `Assets/GameData/Weapon` | `WeaponRuntimeStore` |
| 敌人 | `Assets/GameData/Enemy` | `EnemyRuntimeStore` |

RuntimeStore 的职责：

- 通过 Addressables 加载 Catalog。
- 按 id 建立运行时字典。
- 检查重复 id。
- 维护 `Version` 和 `IsReady`。
- 在 ECS 中由 Ready Singleton 驱动 Apply System。
- 对 Buff 和 Damage Pipeline 这类高频数据构建 DOTS Blob。

## DOTS 战斗系统

### Attribute

属性由 `AttributeVector` 表示，包含 `Base` 和 `Current` 两组值。当前支持：

- `MaxHP`
- `Attack`
- `MoveSpeed`
- `CD`
- `Armor`
- `CritRate`
- `CritDamage`
- `DamageTakenMul`

`AttributeModifier` 支持 `Add`、`Mul`、`Override` 三种操作。`AttributeAggregateSystem` 会聚合自身 Buff、敌人全局 Buff、敌人分类 Buff，并输出最终属性。

### Damage Pipeline

伤害计算被拆成可配置步骤：

- `BlendPlayerAttack`
- `BaseDamage`
- `Crit`
- `Armor`
- `Multiply`

每个步骤带有 `id`、`type`、`value`、`priority` 和 `supportedTypes`。运行时流程：

```text
DamagePipelineConfig
  -> BuildBlob()
  -> BasePipelineRef
  -> PipelinePatch Buffer
  -> PatchDirtySystem 计算 hash
  -> PipelineBuildSystem 合成最终 Pipeline Blob
  -> DamageExecuteSystem 执行伤害
  -> ApplyDamageSystem 扣血/治疗/击杀事件
```

Patch 支持：

- `AddStep`
- `RemoveStep`
- `ModifyStep`

Buff 和配置都可以向同一条伤害链写入 Patch。

### Buff

Buff 由 `BuffConfig` 配置，运行时转换为 `BuffDefinitionBlob`。支持的效果类型：

- `AttributeModifier`：修改属性。
- `DamagePipelinePatch`：动态修改伤害链。
- `PeriodicDamage`：周期伤害。
- `PeriodicHeal`：周期治疗。
- `State`：控制状态，例如禁用移动。
- `Trigger`：响应命中、受伤、击杀、Buff 添加、Buff 过期等事件。

主要系统：

- `BuffApplySystem`
- `BuffExpireSystem`
- `BuffAttributeModifierSystem`
- `BuffStateSystem`
- `BuffDamagePipelinePatchSystem`
- `BuffPeriodicSystem`
- `OnHitBuffTriggerSystem`
- `OnDamagedBuffTriggerSystem`
- `OnKillBuffTriggerSystem`
- `OnBuffApplyBuffTriggerSystem`
- `OnBuffExpireBuffTriggerSystem`

### 武器统一管理

玩家实体持有 `WeaponConfigRef` 和运行时 `WeaponData` Buffer。`WeaponApplySystem` 根据配置创建武器实体，并把武器攻击所需的属性、伤害链、Patch、Buff Buffer 都挂到武器实体上。

攻击执行由 `PlayerAttackSystem` 统一处理，当前支持：

- `AimCloestEnemy`：朝最近敌人发射。
- `CircleBurst`：环形发射。

武器预制体通过 `WeaponPrefabRegistryAuthoring` 以 `weaponId -> prefab` 的形式注册。

### 敌人统一管理

敌人生成器持有 `EnemyConfigRef` 和运行时 `EnemyData` Buffer。`EnemyApplySystem` 根据配置加载敌人数据，`EnemySpawnSystem` 按统一逻辑生成敌人。

敌人支持分类：

- `Normal`
- `Elite`
- `Boss`
- `Alien`
- `ReaperAlien`

分类用于共享 Buff 或属性修正。敌人预制体通过 `EnemyPrefabRegistryAuthoring` 以 `enemyId -> prefab` 的形式注册。

## Lua 与 ECS 桥接

Lua 不能直接随意修改 ECS 世界，而是通过命令队列进入 ECS 系统：

```text
Lua ECSSystem
  -> ECSCommandFactory
  -> ECSModelBridge.SendCommand
  -> ECSCommandBuffer.Enqueue
  -> ECSExecutorSystem.OnUpdate
  -> EntityManager 执行命令
```

当前命令能力包括：

- 应用 Buff。
- 解锁武器。
- 解锁敌人。
- 对指定敌人分类应用 Buff。
- 对所有敌人应用全局 Buff。
- 清理敌人共享 Buff 状态。

相关文件：

- `Assets/Scripts/Lua/System/ECSSystem.lua.txt`
- `Assets/Scripts/CommandFactory/ECSCommandFactory.cs`
- `Assets/Scripts/Common/ECSCommandBuffer.cs`
- `Assets/Scripts/Common/ECSModelBridge.cs`
- `Assets/Scripts/DOTS/System/ECSExecutorSystem.cs`

## 常见扩展方式

### 新增武器

1. 在 `Assets/GameData/Weapon/WeaponConfigs` 新建 `WeaponConfig`。
2. 配置武器 id、冷却、检测范围、发射模式、弹体数量、伤害类型、属性集 id、伤害流水线 id 和 Patch id。
3. 将配置加入 `WeaponConfigCatalog.asset`。
4. 在场景中的 `WeaponPrefabRegistryAuthoring` 添加 `weaponId -> prefab` 绑定。
5. 若要让玩家开局拥有该武器，在 `PlayerAuthoring.weapons` 中加入 id。
6. 若要运行时解锁，可从 Lua 调用 `ECSSystem.UnlockWeapon()` 或扩展对应命令。

### 新增敌人

1. 在 `Assets/GameData/Enemy/EnemyConfigs` 新建 `EnemyConfig`。
2. 配置 id、分类、生成间隔、每次生成数量、生成距离和伤害类型。
3. 将配置加入 `EnemyConfigCatalog.asset`。
4. 在场景中的 `EnemyPrefabRegistryAuthoring` 添加 `enemyId -> prefab` 绑定。
5. 在 `EnemySpawnerAuthoring.enemies` 中加入该敌人 id。

### 新增 Buff

1. 在 `Assets/GameData/Buff/Buffs` 新建 `BuffConfig`。
2. 配置 buffId、持续时间、最大层数和堆叠策略。
3. 添加一个或多个效果：
   - 属性修改填 `AttributeModifier` 字段。
   - 伤害链修改填 `PipelinePatch` 字段。
   - 周期伤害/治疗填 `Periodic` 字段。
   - 控制状态填 `State` 字段。
   - 触发效果填 `Trigger` 字段。
4. 将 Buff 加入 `BuffCatalog.asset`。
5. 通过配置、Lua 命令或触发效果写入 `ApplyBuffRequest`。

### 新增伤害流水线或 Patch

1. 在 `Assets/GameData/DamagePipeline/DamagePipelineConfigs` 新建 `DamagePipelineConfig`。
2. 按优先级配置多个 `DamageStepConfig`。
3. 将 Pipeline 加入 `DamagePipelineCatalog.asset`。
4. 如果需要动态修改，在 `DamagePipelinePatchConfigs` 新建 `DamagePipelinePatchConfig`。
5. 将 Patch 加入 `DamagePipelinePatchCatalog.asset`。
6. 在武器、敌人或 Buff 配置中引用 Pipeline/Patch id。

### 新增 Lua UI

1. 新建 C# `UIPanel` 子类，只做 Unity 组件引用和事件绑定。
2. 在 `Assets/Scripts/Lua/UI` 下添加对应 Presenter。
3. 在 Presenter 中注册 `UIEvent`，将 UI 行为转成 `GameEvent`。
4. 如需业务命令，在 `Assets/Scripts/Lua/Command` 中添加 Command 并在 `GameApp.Init()` 中绑定。
5. 执行 `Tools/Lua/Refresh Address` 刷新 Lua Addressables 地址。

## 注意事项

- Lua 文件以 `.lua.txt` 形式保存，Addressables 地址应去掉扩展名，例如 `Lua/UI/Game/GameUIPresenter`。
- 新增 Lua 文件后需要刷新 Addressables 地址，否则 `LuaManager` 的 CustomLoader 找不到模块。
- 新增 GameData 配置后，需要加入对应 Catalog，并确保 Catalog 已在 `GameData` Addressables Group 中。
- 各类配置 id 必须唯一；RuntimeStore 会在加载时检查重复 id 并输出错误。
- Buff 和 Damage Pipeline 会构建 Persistent Blob，释放逻辑在对应 RuntimeStore 中处理。
- `BootScene` 是推荐入口；直接进入 `TitleScene` 或 `MoonLevel` 可能跳过 Lua 和配置初始化。

## 原始资源与版权

项目使用的资源与原始工程地址为：

- https://tmg.kit.com/survivors-tutorial

请遵循原始资源和教程页面的授权要求使用相关素材与工程内容。
