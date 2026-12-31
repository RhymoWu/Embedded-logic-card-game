# 在 Unity 里跟完一局《内嵌逻辑》

[回到首页](../README.md) · [单页全景图](architecture/Unity-Map.png) · [交互式调用关系图](architecture/Unity-Map.html) · [九页详图](architecture/Unity-Architecture.pdf) · [分步交互图](architecture/Unity-Architecture.html)

第一次读工程，可以先回答一个小问题。玩家把「轻击」拖出手牌，为什么怪物会掉两次血？先追踪一张牌，再追踪一场战斗，最后回头看 Unity 怎么把这些对象放进场景。

## 先在编辑器里认出这些对象

打开 [CardTestScene](../Assets/Scenes/CardTestScene.unity)。在 Hierarchy 搜索对象名，选中后在 Inspector 点引用字段，就能找到对应组件或资源。

| 场景对象 | 重点看哪里 | 能回答什么问题 |
| --- | --- | --- |
| `//GameManager` | GameManager、RoomSystem、CombatManager、RunFlowUI、PauseMenuUI | 这几个组件挂在同一对象上，各管一段流程。总控怎样把奖励界面的确认动作接到开战方法？ |
| `@Player` | Player 的 Init Role Data → [MyRole.asset](../Assets/Assets/config/MyRole.asset) | 最大生命 50、能量 3、每回合抽 5 张、上限 8 张从哪里读？ |
| `///CombatUI` | CombatUIManager 的玩家、手牌、牌堆按钮和状态栏引用 | 结束回合按钮点下去以后，谁收到回调？ |
| `HandLayout` | Card Prefab → [CardUI.prefab](../Assets/Resources/Prefabs/CardUI.prefab) | 场景中的扇形半径为 1200，脚本初始值为 900。为什么画面以 1200 为准？ |
| `MonsterRoot` | CombatManager 的 Monster Root 和 [Monster.prefab](../Assets/Resources/Prefabs/Monster.prefab) | 新怪物挂到哪？上一个怪物什么时候被销毁？ |
| `Main Camera`、`Virtual Camera` | Cinemachine Brain 和虚拟相机 Lens | 正交尺寸为 5.4。Follow 与 Look At 都没填，镜头没有指定跟随对象。 |
| `EventSystem` | 指针输入与 UI 事件 | 按钮的点击、卡牌的悬停和拖动从哪进入脚本？ |

**为什么脚本里的数和画面不一样？** Unity 会把标有 `[SerializeField]` 的字段和可序列化的公开字段写进场景或预制体。已有对象会读保存的值。调整现有的手牌弧度，先改场景中 `HandLayout` 的 Total Angle。调整所有手牌的出牌线，先看预制体的 Play Zone Y。修改脚本中的字段初始值，已有实例可能仍保留旧值。

## 看一次开局

1. [MainMenuController](../Assets/Scripts/Manager/MainMenuController.cs) 在 `Awake` 里获取或创建菜单，给开始按钮注册回调。[GameSceneRoutes](../Assets/Scripts/Manager/GameSceneRoutes.cs) 恢复时间缩放，再按场景名切换。[构建列表](../ProjectSettings/EditorBuildSettings.asset) 只启用了主菜单和战斗两个场景。
2. [GameManager](../Assets/Scripts/Manager/GameManager.cs) 在 `Awake` 补足引用，在 `Start` 创建本局共用的数据和事件对象。场景已挂总控时，标有 `RuntimeInitializeOnLoadMethod` 的补挂逻辑会返回，避免再造一个。
3. [CombatManager](../Assets/Scripts/Room/CombatManager.cs) 启动的协程先 `yield return null`，下一帧才判断是否自动开战。总控在第一帧调用 `SetAutoStartBattle(false)`，先把选择权交给玩家。这样就不用假定两个组件的 `Start` 谁先运行。
4. [RoomSystem](../Assets/Scripts/Room/RoomSystem.cs) 的 `Initialize` 把房间号设成 1。[Player](../Assets/Scripts/PlayerRole/Player.cs) 重新创建牌库。总控用 `BuildStarterCards` 提供 19 张初始牌，并给最终的牌库重新绑定事件。
5. `MonsterConfig` 写在 RoomSystem.cs 末尾。它把第 1 至 7 间映射到 4001 至 4007。即使 Inspector 的 Start Monster Id 写着 4003，准备第一场时也会改成 4001。4008 已有定义，当前路线没排到它。

## 跟一张装备牌

打开[装备图](architecture/04-equipment.png)，将完整卡池里的「猛击」2001 装在主牌库中的「轻击」2005 上。

| 观察点 | 变量或方法 | 这时的数据 |
| --- | --- | --- |
| 选装备 | `RoomSystem.GetEquipSources` | 按费用和名称排序，为完整卡池的每个模板新建一个来源实例。跳过三轮奖励也能装备。 |
| 选目标 | `GetEquipTargets`、`TryEquip` | 目标得有空槽。两张同名轻击各有自己的 `InstanceId`，只改变选中的那张。 |
| 合并效果 | `RefreshEffectiveBuffChain` | 复制装备提供的步骤、额外步骤和基础步骤。标成 Self 的 1003 至 1007 在牌上改参数。 |
| 重建战斗牌堆 | `DeckSystem.StartBattle` | 给主牌库的每张牌做副本，连同已有装备一起复制。副本产生新编号，仍引用原来的基础定义。 |
| 实际出牌 | `Player.PlayCard` | 轻击原有的 1001 攻击从 6 × 1 变成 8 × 2。猛击自己的 16 点攻击不会额外执行。 |
| 观察伤害 | `BuffManager.ExecuteAction` | 没有强壮时两次各打 8 点。对方有 5 点盾，第一次掉 3 血，第二次掉 8 血。若出牌者有 1 层强壮，两击各加 1 点。 |

这里有三种不同寿命的数据。[CardData](../Assets/Scripts/Card/CardData.cs) 是共享定义，[CardInstance](../Assets/Scripts/Card/CardInstance.cs) 记录每张牌的插槽和费用，[DeckSystem](../Assets/Scripts/Deck/DeckSystem.cs) 管理一局的主牌库与一场的四个牌堆。下个房间保留主牌库，玩家的生命、能量、护盾和状态会在开战时重新初始化。

## 从松手到扣血

沿[第 05 页](architecture/05-input.png)设置断点。拖过出牌线后松手，逐步执行。

1. [CardUI](../Assets/Scripts/UI/CardUI.cs) 用 `RectTransformUtility` 把屏幕坐标换成父容器坐标。它比较的是卡牌的 `anchoredPosition.y` 和 150。指针碰到怪物并非出牌条件。
2. [HandLayoutManager](../Assets/Scripts/UI/HandLayoutManager.cs) 把请求转给 [CombatUIManager](../Assets/Scripts/UI/CombatUIManager.cs) 的 `OnCardPlayRequested`。脚本从视图列表移除卡牌并启动 DOTween 飞行动画。这时 `DeckSystem.Hand` 里仍有牌。
3. `Player.PlayCard` 检查手牌成员和费用，扣能量，再把有效步骤交给 [BuffManager](../Assets/Scripts/Buffs/BuffManager.cs)。普通攻击会在这里执行。卡上的 `AttachTarget` 决定效果交给谁，状态定义里的 `Target` 决定最后作用于谁。
4. `DeckSystem.PlayCard` 从手牌移除实例，触发 `OnCardPlayed`，然后移进弃牌堆或消耗堆。最后发出 `OnPileChanged` 和 `OnHandChanged`。界面收到通知才更新数字与位置。

**最后一击的判定时机**　拖牌走的是 `Player.TryPlayCard`。另一个同名入口 `CombatManager.TryPlayCard` 带有阶段检查和即时胜负检查，但这里没有调用它。若怪物血条消失却没立刻弹出胜利提示，可以在 `CheckResult` 设断点，再点「结束回合」观察调用顺序。

## 战斗、状态和时间

[CombatEvents](../Assets/Scripts/Tempo/CombatEvents.cs) 用 C# 事件通知开战、回合开始、回合结束和出牌。[BuffData.cs](../Assets/Scripts/Buffs/BuffData.cs) 同时定义规则和运行中的 `BuffInstance`。[BuffAction.cs](../Assets/Scripts/Buffs/BuffAction.cs) 把伤害、加盾、层数减半等单步操作组合成 `ActionChain`。玩家与怪物都实现 [ICombatUnit](../Assets/Scripts/Tempo/ICombatUnit.cs)，同一套操作因此能作用在双方身上。

| 时机 | 可以追踪的例子 |
| --- | --- |
| 出牌时 | 1001 攻击、1002 格挡可立即执行。1108 献祭先挂到自身，在牌库发出出牌事件后执行。 |
| 单位回合开始 | 1101 燃烧先按层数造成伤害，再把层数减半并向下取整。1107 爆炸读取引爆时的燃烧层数。 |
| 单位回合结束 | 1102 印记达到 10 层才造成 50 点固定伤害并清空。随后处理剩余回合数和过期清理。 |
| 计算每次攻击或格挡时 | 1103 强壮加到每次攻击，1104 坚固加到每次格挡。多段攻击会多次使用加成。 |

[MonsterData](../Assets/Scripts/Monster/MonsterData.cs) 保存出招顺序，[MonsterInstance](../Assets/Scripts/Monster/MonsterInstance.cs) 保存眼前这只怪物的生命、护盾和意图。第一个回合预告编号 0，行动时取 `Turn - 1`，行动后预告编号 `Turn`。超过技能列表长度时取余，重新从头出招。

**三个计时方式可以在同一场战斗里对照。**

- 点结束回合后，DOTween 的 0.4 秒延时跟随游戏时间。怪物回合里的 `WaitForSeconds(0.5f)` 也跟随游戏时间。暂停期间这两个等待都会停下。
- [PauseMenuUI](../Assets/Scripts/UI/PauseMenuUI.cs) 在 `Update` 监听 Esc。奖励或结算层打开时，暂停入口被挡住。战斗暂停时保存原速度，恢复时还原。菜单动画用 `SetUpdate(true)`，时间缩放为 0 时仍能播放。
- 玩家获胜后，总控用 `WaitForSecondsRealtime(3f)` 等待 3 秒，再通知房间系统。前六场胜利后重新选牌，最后一场胜利后显示结算。

## 剩下的脚本去哪里找

| 要改的内容 | 入口与分工 |
| --- | --- |
| 角色参数 | [InitRoleData](../Assets/Scripts/PlayerRole/InitRoleData.cs) 定义 ScriptableObject 的字段。当前玩家引用的资产在 [Assets/Assets/config](../Assets/Assets/config)。 |
| 卡牌和状态的来源 | [DataBase](../Assets/Scripts/Datas/DataBase.cs) 按 ID 建字典。当前卡牌从静态注册表读取，怪物加载方法为空，状态使用内置的 10 条定义。默认表没有 CursedBuff 标签，选奖励时不会抽到诅咒。 |
| 查看旧的效果草稿 | [CardAbilityResolver](../Assets/Scripts/Deck/CardAbilityResolver.cs) 只打印日志。排查真实伤害从 Player 和 BuffManager 入手。 |
| 主菜单和暂停布局 | [MainMenuView](../Assets/Scripts/UI/MainMenuView.cs) 与 [PauseMenuView](../Assets/Scripts/UI/PauseMenuView.cs) 暴露按钮和面板。外观在 [UI 预制体目录](../Assets/Resources/Prefabs/UI) 中改。 |
| 奖励、装备、结算 | [RunFlowUI](../Assets/Scripts/UI/RunFlowUI.cs) 根据选择结果切换页面。[RunFlowView](../Assets/Scripts/UI/RunFlowView.cs) 保存容器引用。[RunFlowButtonItemView](../Assets/Scripts/UI/RunFlowButtonItemView.cs) 与 [RunFlowTextItemView](../Assets/Scripts/UI/RunFlowTextItemView.cs) 分别展示可点的选项和说明行。 |
| 查看牌堆 | [PileViewerUI](../Assets/Scripts/UI/PileViewerUI.cs) 接收目标列表并排网格，[CardPreviewItem](../Assets/Scripts/UI/CardPreviewItem.cs) 填充卡名、描述、费用和装备标记。 |
| 动效 | [IntentTextEffect](../Assets/Scripts/UI/IntentTextEffect.cs) 可让意图文字闪色和缩放。[BackgroundFloat](../Assets/Scripts/UI/BackgroundFloat.cs) 用正弦做浮动，也能叠加逐渐衰减的受击抖动。两者都需要对应组件已挂载。 |
| 音效 | `CardAudioPlayer` 在 [Player.cs](../Assets/Scripts/PlayerRole/Player.cs) 末尾。抽牌和技能播放短音效，场景自己的 AudioSource 负责循环背景音乐。 |

## 读资源引用时容易漏掉的两步

1. **有文件还要看实际引用。** 怪物定义会加载 `Sprites/Monsters/{id}`。当前生成路径中，`EnsureMonsterVisual` 在缺少精灵时创建占位图，未见它把 `MonsterData.Sprite` 赋给渲染器。排查怪物外观时，分别观察数据和 SpriteRenderer 上的 sprite。
2. **有字段还要看谁在读。** 卡牌查图路径是 `Sprites/Cards/{id}`，当前仓库没有该子目录，视图会保留预制体背景。状态图标按 `Icons/Buffs/{id}` 查找。加载路径相对 Resources，文件扩展名省略。换图时连同 `.meta` 一起移动，可保留场景和预制体已经保存的引用。
