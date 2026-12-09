# Step17P 动作与钓鱼精修

## 1. 本次目标与边界

仅调整四个水壶Clip、现有钓鱼UI/反馈和轻量鱼线水花；不重新切图，不重绘角色。Rival Walk/Idle及176张人物Sprite、PPU/Pivot/Transform/Collider/Sorting、Animator结构保持。没有新增运行时脚本。

## 2. 与前序步骤的联系

Step03工具单次Animation Event继续驱动Step06农田，Step05跨日/睡眠与Step14天气照旧。Step15 JSON v1、31物品注册、九鱼价格/水域、Step16两个AudioSource和原HUD保持。Step17唯一钓鱼FSM、背包/两箱/商店/唯一满包落地复用；当前行走以RivalWalk为准，旧发色色差诊断已过时，本次未据此更改外观。

## 3. 模块与流程

WateringCan原五帧非匀速0/.18/.28/.46/.64秒，末帧保持到.8秒；.28秒唯一接触/.8秒唯一结束。原ToolController命中去重、锁定朝向/移动与湿地判定继续生效，未加入计时器第二条触发链。斧镐锄仍.4秒。

钓鱼仍Casting→Waiting→BiteWindow→Minigame→Caught/Failed→Idle；键位不变。面板由中心306×232改为右上HUD下方176×226。距离0捕获，张力95%持续.3秒断线；颜色与文字都来自真实Mood和Tension。预警金色低频脉冲、挣扎橙红、疲劳绿色；原Reeling按1/1.15/1.35/.7倍播放，避免原1.8倍快闪。四向手部线起点可调，小水花仅一条复用材质的5点LineRenderer，无粒子系统/新音效管理器。

## 4. 文件与可调参数

Animation/Step17/WateringCan_*.anim是水壶时间与事件的唯一正式入口，非匀速时间详见ANIMATION_TIMING.md；Editor/Step17Polish/Step17PolishSetup菜单可明确重设水壶时序。紧凑布局只首次应用，已有MoodBand后保留手工布局。FishingController的reelingSpeeds、rodAnchors、struggleShake，以及FishingUI的四种状态色/warningPulseHz可Inspector调整。FishDefinition的weight/resistance/sprintStrength/stateDurations与UI reel/slack/tension速率仍是原参数，九种鱼本次未改数值。

## 5. 后续接口

沿用FishDefinition、RollFish和Cue四类音效事件，后续可人工调参或由美术提供正确Up水壶动作；没有提前开发新鱼类AI、品质、鱼饵、体力或复杂动画框架。

## 6. 跨Step修改影响

运行时仅FishingUI.cs/FishingController.cs有表现层改动；PlayerToolController仅更新注释。水域/农业/交易/天气/NPC/任务/存档算法均未改。源PNG及所有既有meta保持。主场景只调整已有钓鱼UI并接入MoodBand/水花，三个室内字节不变。F5/F9 Busy、Esc/转场/睡觉/跨日清理继续生效，小水花也随取消/成功/失败隐藏。

## 7. 验证与最短人工步骤

先水壶130项动作回归，再20项快速连点/接触/湿地/解锁；之后海/淡水自然输入、三策略30/60/120Hz夹具、两箱/丢弃/满包/室内/天气/存读档及Windows双进程验证。精确数量与实际性质见VALIDATION.md；这不是人工体验结论。测试存档全部在Logs隔离槽。

1. Editor用原F8准备四工具，在农田四向浇水，观察0.8秒准备/出水/收回。
2. 快速连点，确认只湿润一次且结束能立即移动；再用斧镐锄确认仍利落。
3. 普通新游戏去鱼店第二页100G买竿，海边/池塘左键抛竿，!时Space；正常/疲劳收线，预警/挣扎松开。
4. 491×262、640×360、960×540检查右侧面板与角色/浮漂，观察张力降低。
5. 获鱼、出售、F5保存，退出新进程F9读取；钓鱼中F5/F9应Busy，Esc可取消。

新版包：Builds/Step17Polish-Windows/Step17Polish.exe。旧包保留。

## 8. 限制与后续优化

人工连续试玩与听感NOT TESTED。Up水壶第2/3帧仍待美术修正：壶身与壶口均向右倾倒，水花与壶口连通；仅平移水花将使其脱离壶口，翻转/移动水壶会改变手部遮挡。本次遵循任务书保留方案，不制造错误遮挡，不改人物本体或源图。九鱼平衡仅确定性策略复核，不能替代人工手感评判。
