# Embedded logic card game

《内嵌逻辑》是一款用 Unity 制作的回合制卡牌游戏。每个房间开战前，你可以把一张牌的效果装到另一张牌上。比如「轻击」原本花 1 点能量打 6 点伤害，装上「猛击」后，费用不变，改为打两次，每次 8 点。

## Unity 项目全景图

[交互式全景图](docs/architecture/Unity-Map.html) · [下载演示 HTML](https://github.com/RhymoWu/Embedded-logic-card-game/raw/refs/heads/main/docs/architecture/Unity-Map.html) · [高清 PNG](docs/architecture/Unity-Map.png) · [矢量 SVG](docs/architecture/Unity-Map.svg) · [单页 PDF](docs/architecture/Unity-Map.pdf) · [可编辑的 draw.io](docs/architecture/Unity-Map.drawio)

用浏览器打开下载的 HTML，点 **播放演示**，跟着一场战斗从主菜单走到第 2 个房间。图上的圆点沿箭头移动，旁边同步显示函数、数据、作用和源码行号。点击文件名可以切换源码片段。演示和代码摘录都能离线看，打开 GitHub 原文件需要联网。

按 **空格** 暂停或继续，按 **← / →** 退一步或进一步。可以拖进度条、调倍速，或从下拉菜单跳到 18 个环节中的任意一个。取消「跟随镜头」可以一直看全图。按 **Esc** 退出演示，再点「继续演示」能接着看。

这 167 步按项目源码编排，固定了选牌、洗牌和出牌顺序，方便反复对照。实际游玩会随机抽牌。推荐先看三处。

| 跳到哪一段 | 对照源码看什么 |
| --- | --- |
| 第 42–58 步 · 拖出强化轻击 | 从松手到扣费，哥布林的生命为什么分两次从 100 降到 84？ |
| 第 81–90 步 · 雨血与献祭 | 为什么先登记献祭，等牌离手后才扣玩家的血？ |
| 第 149–167 步 · 最后一击和结算 | 哥布林生命归零后，为什么还要点「结束回合」才判胜？ |

从中央的 **CombatManager** 开始读。往上看开局和房间推进，往左看牌库与拖牌，往右看怪物与状态结算。蓝色实线表示方法调用，绿色虚线表示数据流向，紫色点线表示事件回调。

[![《内嵌逻辑》Unity 项目全景图，展示模块间的方法调用、数据流向和事件回调](docs/architecture/Unity-Map.png)](docs/architecture/Unity-Map.png)

自由浏览时，选择「开局」「出牌」「回合」或「伤害」可单独高亮一条流程。点模块看上下游，点连线上的字看调用细节，按 Esc 返回全图。[图标许可](docs/architecture/Lucide-LICENSE.txt)

## 九页分步图

[九页 PDF](docs/architecture/Unity-Architecture.pdf) · [离线交互图](docs/architecture/Unity-Architecture.html) · [可编辑的 draw.io 源文件](docs/architecture/Unity-Architecture.drawio) · [脚本索引与调试练习](docs/Unity-Guide.md)

在 GitHub 上可直接点开下面的图片。下载 HTML 后用浏览器打开，可以搜索卡名或脚本、滚轮缩放、拖动画布。选中模块后，点右上角的「查看源码」就能打开对应文件。离线时仍能读图，跳转到 GitHub 需要联网。

| 想弄清楚的问题 | 对应的图 |
| --- | --- |
| 一局游戏由哪些系统共同完成？ | [01　项目总览](docs/architecture/01-overview.png) |
| 场景怎么启动，角色数值从哪里来？ | [02　场景与数据](docs/architecture/02-startup.png) |
| 换房间后保留什么？抽空了怎么洗牌？ | [03　房间与牌堆](docs/architecture/03-deck.png) |
| 为什么 1 费的「轻击」能打出 8 × 2？ | [04　装备怎么算](docs/architecture/04-equipment.png) |
| 松开鼠标后，谁扣费、谁把牌移出手牌？ | [05　拖牌与出牌](docs/architecture/05-input.png) |
| 怪物怎么预告下一招？哪一步判胜负？ | [06　回合与胜负](docs/architecture/06-turns.png) |
| 燃烧、爆炸和印记什么时候生效？ | [07　状态与伤害](docs/architecture/07-effects.png) |
| 飞牌、血条、粒子和音效怎么配合？ | [08　画面与声音](docs/architecture/08-presentation.png) |
| 想改界面、镜头、数值或规则，打开哪个文件？ | [09　工程目录](docs/architecture/09-files.png) |

## 打开工程

用下面的命令把工程放进名为 `Card` 的本地目录。仓库根目录就是 Unity 工程根目录。

```sh
git clone https://github.com/RhymoWu/Embedded-logic-card-game.git Card
```

1. 在 Unity Hub 中添加 `Card`，选择 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) 记录的 **2021.3.16f1**。
2. 等待导入，在 Project 窗口打开 [MainMenu.unity](Assets/Scenes/MainMenu.unity)，点击 Play。选择「开始游戏」进入 [CardTestScene.unity](Assets/Scenes/CardTestScene.unity)。直接打开后者可跳过主菜单。
3. 每间选择或跳过 3 轮奖励，再装备一张牌或跳过。战斗中把牌向上拖到出牌区，松手打出。按 Esc 打开或关闭暂停菜单。

### 运行检查

本机用 Unity 生成的 C# 工程编译通过。启动隔离副本时，Unity 批处理未能取得有效许可，尚未完成编辑器内试玩。工程 [包清单](Packages/manifest.json) 声明的 URP 是 `14.0.12`，本机 2021.3.16f1 编辑器内置的是 `12.1.8`。如首次导入遇到渲染包问题，先核对 Package Manager 实际解析的版本。

现有的 [UI 与流程说明](README_UI_AND_FLOW.md) 记录了预制体的组织方式。仓库保留了 Unity 资源与对应的 `.meta` 文件，本地缓存、编辑器个人设置和打包产物由 [.gitignore](.gitignore) 排除。
