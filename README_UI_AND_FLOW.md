# UI And Flow README

本文说明当前项目里 UI 与流程的组织方式，重点覆盖这次改造后的运行时 UI 方案。

## 1. 当前结论

项目现在是两层结构：

- 战斗主 UI 仍然以场景内节点和现有 prefab 为主。
- 主菜单、暂停菜单、RunFlow 奖励/装备/结算 UI 已经从“纯代码造树”改成“控制器 + 可编辑 Prefab + Serialized Reference”。

也就是说：

- 逻辑脚本只负责流程、数据填充、按钮回调、DOTween 动画。
- 具体布局、颜色、字号、按钮尺寸、遮罩层、面板结构，都在 Unity Prefab 里维护。
- 场景里控制器通过序列化引用拿到 prefab；如果旧场景没绑引用，代码仍会用 `Resources` 做兜底加载，避免直接失效。

## 2. 这次新增的 UI 结构

### 2.1 Main Menu

- 控制器：`Assets/Scripts/Manager/MainMenuController.cs`
- View 绑定脚本：`Assets/Scripts/UI/MainMenuView.cs`
- Prefab：`Assets/Resources/Prefabs/UI/MainMenuView.prefab`
- 场景入口：`Assets/Scenes/MainMenu.unity` 中的 `//MainMenu`

当前职责：

- `MainMenuController` 负责 Start/Quit 回调、入场动画、背景 glow 呼吸动画。
- `MainMenuView` 只暴露标题、副标题、按钮、glow 区域等可编辑引用。
- 真正的按钮样式、文字排版、背景层级都在 prefab 里改。

### 2.2 Pause Menu

- 控制器：`Assets/Scripts/UI/PauseMenuUI.cs`
- View 绑定脚本：`Assets/Scripts/UI/PauseMenuView.cs`
- Prefab：`Assets/Resources/Prefabs/UI/PauseMenuView.prefab`
- 场景绑定：`Assets/Scenes/CardTestScene.unity` 的 `//GameManager` 上挂有 `PauseMenuUI`

当前职责：

- `PauseMenuUI` 负责暂停条件判断、`Escape` 热键、恢复/返回主菜单回调、DOTween 开关动画。
- `PauseMenuView` 只暴露 pause 按钮、overlay、主面板、Resume/Main Menu 按钮。
- 暂停面板的布局和文案默认值都在 prefab 里。

### 2.3 RunFlow UI

- 控制器：`Assets/Scripts/UI/RunFlowUI.cs`
- View 绑定脚本：`Assets/Scripts/UI/RunFlowView.cs`
- 动态项 prefab：
  - `Assets/Scripts/UI/RunFlowButtonItemView.cs`
  - `Assets/Scripts/UI/RunFlowTextItemView.cs`
  - `Assets/Resources/Prefabs/UI/RunFlowButtonItem.prefab`
  - `Assets/Resources/Prefabs/UI/RunFlowSectionLabel.prefab`
  - `Assets/Resources/Prefabs/UI/RunFlowFooterNote.prefab`
- 主面板 prefab：`Assets/Resources/Prefabs/UI/RunFlowView.prefab`
- 场景绑定：`Assets/Scenes/CardTestScene.unity` 的 `//GameManager` 上挂有 `RunFlowUI`

当前职责：

- `RunFlowUI` 负责奖励选择、装备阶段、Run 结果展示、按钮回调和面板动画。
- `RunFlowView` 负责暴露标题、副标题、滚动区域、内容容器、底部容器，以及三个动态子项 prefab 引用。
- 奖励卡项、装备项、底部说明文本不再临时 `new GameObject`，而是实例化 prefab 模板。

## 3. 当前核心脚本分工

### 3.1 总控层

- `Assets/Scripts/Manager/GameManager.cs`
  - 初始化 DB、Buff、Player、Combat、Room
  - 连接 `RunFlowUI`、`PauseMenuUI`
  - 串联“奖励 -> 装备 -> 战斗 -> 下一层/结算”

- `Assets/Scripts/Manager/GameSceneRoutes.cs`
  - 场景名常量和切场景入口

- `Assets/Scripts/Manager/MainMenuController.cs`
  - 主菜单流程控制

### 3.2 战斗层

- `Assets/Scripts/Room/CombatManager.cs`
  - 战斗状态机
  - 回合推进、胜负事件

- `Assets/Scripts/PlayerRole/Player.cs`
  - 玩家数值、出牌接口、牌组入口

- `Assets/Scripts/Deck/DeckSystem.cs`
  - 抽牌堆、弃牌堆、消耗堆、主牌库、装备逻辑

### 3.3 Roguelike 流程层

- `Assets/Scripts/Room/RoomSystem.cs`
  - 每层奖励轮次
  - 装备阶段
  - 当前层推进
  - Run 胜负

### 3.4 战斗 UI 层

- `Assets/Scripts/UI/CombatUIManager.cs`
- `Assets/Scripts/UI/HandLayoutManager.cs`
- `Assets/Scripts/UI/CardUI.cs`
- `Assets/Scripts/UI/PileViewerUI.cs`

这些仍主要是场景节点 + prefab 体系。

## 4. 现在该怎么改 UI

### 4.1 推荐方式

优先在 Unity 里直接改 prefab：

- `MainMenuView.prefab`
- `PauseMenuView.prefab`
- `RunFlowView.prefab`
- `RunFlowButtonItem.prefab`
- `RunFlowSectionLabel.prefab`
- `RunFlowFooterNote.prefab`

适合改的内容：

- 面板大小
- 间距、锚点、对齐方式
- 文案默认值
- 按钮颜色、底图颜色
- 字体大小、文本区域尺寸
- 遮罩和背景层次

### 4.2 什么时候还需要改代码

只有下面这些情况才优先改脚本：

- 流程节点变了
- 奖励/装备规则变了
- 按钮回调变了
- 进出场动画时序变了
- 动态列表的生成规则变了

涉及的脚本主要是：

- `GameManager`
- `RoomSystem`
- `RunFlowUI`
- `PauseMenuUI`
- `MainMenuController`

## 5. 当前运行流程

1. 进入 `MainMenu`
2. 点击开始，切到 `CardTestScene`
3. `GameManager.Start()` 初始化数据与系统
4. `RoomSystem.PrepareCurrentBattle()`
5. `RoomSystem.EnterRewardPhase()`
6. `RunFlowUI.ShowRewardSelection()`
7. 玩家完成 3 轮奖励选择
8. 进入装备阶段
9. 奖励/装备结束后 `GameManager.StartBattleAfterPreparation()`
10. `CombatManager.EnterBattle()`
11. 胜利后推进下一层并再次弹出 `RunFlowUI`
12. 失败或最终通关后显示 Run 结果面板

## 6. 这套新方案的维护原则

1. 控制器不再负责搭 UI 树，只负责逻辑与动画。
2. View 脚本只做节点引用暴露，不写流程。
3. 动态列表项也尽量走 prefab 模板实例化，不再手写 `new GameObject(...)`。
4. 场景内优先使用 serialized prefab 引用；`Resources.Load` 只作为旧场景/漏绑时的回退。
5. 正式开局牌组入口仍然只认 `GameManager.BuildStarterCards()`。

## 7. 后续如果继续往前推进

下一步比较合理的是：

1. 给 `CombatUIManager` 这一套也补一个明确的 View/Binder 层，统一战斗 UI 的 Inspector 绑定方式。
2. 把 `GameManager` 上的 UI 控制器拆到单独 `UIRoot` 节点，减少总控对象职责。
3. 如果后面 UI 变复杂，再加一层 `UIScreenManager` 统一控制遮罩、层级和切屏。

当前版本已经完成的关键点是：

- 三块运行时 UI 不再在 `Initialize()` / `Awake()` 里整棵代码生成。
- 三块 UI 都有可编辑 prefab。
- 场景中已有 serialized 引用接到控制器上。
- README 已切换到 prefab 驱动方案。
