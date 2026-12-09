# Step17 — 钓鱼与角色完整动作

## 1. 本步目标与边界

重新扫描本次九张角色源图，生成176张正式帧、40个Clip和独立Controller，接回原玩家；加入海6/池塘3种鱼、可购买的原木鱼竿和张力×距离小游戏。继续使用24格背包、前8格快捷栏。鱼饵、耐久、品质、技能、烹饪与真实绳物理留待后续。

## 2. 与 Step00–16 的联系

Step03原Animator/工具事件负责动作，Step09原鱼店负责100G购竿及九鱼出售；Step12原Additive转场取消钓鱼；Step14原季节天气保持，水域只读取原地图；Step15沿用JSON v1和ID注册，Step16原Canvas/EventSystem/深绿金色UI与两个AudioSource继续使用。未运行旧Setup，旧资源保留。

## 3. 核心模块与流程

派生帧统一640×640、180PPU，脚底Pivot(320,160)，人物站立身体约260px；同一源图只用一种Nearest缩放，工具举高不放大身体。详见[逐帧映射](ANIMATION_MAP_STEP17.md)、[正式帧预览](ANIMATION_PREVIEW_STEP17.png)、[侧面短序列](WALK_SEQUENCE.gif)。左右0/2帧按用户授权，仅把原腿鞋像素向中心移18px制作非AI收腿帧；原PNG未改。

原ToolController左键入口选择鱼竿→真实Ground/Water/Surf/Board查询+前向障碍检测→Casting(.5s)→Waiting(2–5s)→BiteWindow(1.1s)→Minigame→Caught/Failed→Idle。只选本水域配置并按权重抽一次。Space按住收线且加张力，松开降张力但鱼游远；Normal→Warning→Struggling→Tired循环，分别改变节奏与反抗。成功距离0，断线或逃远失败。成功唯一结算：原背包加1，满包则原Spawner岸上落1。结果显示真实抽中鱼图标。[阶段实拍](FISHING_SEQUENCE.png)。

## 4. 文件与可调参数

| 入口 | 职责和参数 |
|---|---|
| Scripts/Fishing/FishingController.cs / Player_Blonde | 唯一流程状态机、biteDelay2–5、biteSeconds1.1、四阶段动画、取消、一次结算与Cue事件 |
| Scripts/Fishing/FishingUI.cs / Step17_FishingUI | 数值和单窗口；reelSpeed.11/slackSpeed.025/tensionGain.09/release.30；高张力.95持续.3秒断线；距离.99持续.6秒逃脱 |
| Scripts/Fishing/FishDefinition.cs / Data/Fishing | item/region/weight/resistance/sprintStrength/stateDurations；简单/中等/难权重3/2/1，反抗.3/.6/.85 |
| Scripts/Fishing/FishingWater.cs / Step17_FishingWorld | 真实Tilemap与碰撞查询；2–4格可调至5，池塘原地图椭圆中心44,49半径4.8,3.2 |
| Animation/Step17 | Direction0下1右2上3左；Idle/Walk/ToolActive/Fishing；40个Clip，禁止另一个运行时写sprite链路 |
| Data/Items / Data/Shops/BeachShop.asset | 新10个ID，原16商品后追加；鱼堆99/竿堆1；售价见[图标映射](FISH_ASSET_MAP.md) |
| GameAudio | Cast复用water，Bite复用pickup，Caught复用success，Failed复用mine；沿用原音量Inspector |

Walk8fps；工具12.5fps五帧/.4秒，Down斧镐锄与全部水壶在索引2(.16s)命中，其他斧镐锄索引3(.24s)，结束.4s。Casting10fps，Waiting选1/2帧5fps，Reeling8.33fps（Warning×1.35/挣扎×1.8/疲劳×.65），Catch8.33fps/.6秒。

只负责本步的Editor入口为 Tools/Farm Lab/Step17/Setup 与 Setup animation only。已存在的Clip/Item/Fish不重写，已有UI、Fish权重、音量及原资源身份保留；Native Validate实际重复Setup两次证明。工具脚本在Tools/Step17，生成映射可追溯源坐标与SHA；日常调参不必重新跑切片工具。

## 5. 向后续步骤提供的接口

FishDefinition.item可作为任务/食谱/商品引用；region/weight可扩充新水域候选，RollFish(region,value)支持固定随机值验证。FishingController.Cue是四个轻量声音事件，CurrentFish/State/LastResult供后续观察。捕获仍走原AddItem/Spawn，不另建任务总线或钱包。

## 6. 跨 Step 修改影响

旧运行时仅改5处桥接：ItemDefinition追加FishingRod=5；PlayerToolController原左键分支转入钓鱼；InventoryUI统一世界锁/快捷栏锁；SaveSystem.Stable活动钓鱼Busy；GameAudio订阅Cue。原枚举0–4、旧21物品、58资源ID、4NPC/任务、两箱及三个室内保持。SaveData.cs字节不变；注册表21→31，商店16→26。正在钓鱼不写盘。Esc、移除鱼竿、强制解锁、转场、跨日和睡觉清理鱼线/UI/动画速度；F5/F9活动中Busy。天气和农田跨日算法未改。

## 7. 验证方法和证据

原生检查160项PASS；Play回归123项PASS（其中数值/存档夹具另有标记）；Windows结果见下列交付记录。详见[原生检查](VALIDATION.md)、[Play输入回归](PLAYMODE_VALIDATION.md)及[交付](DELIVERY.md)。Editor自然路线从300G空包出生点WASD进店、实际uGUI买竿、走到海边和池塘真实钓鱼，卖鱼并F5；仅临时放慢日历。后续满包/日期/九鱼序列使用明确API夹具。Release使用位置夹具缩短步行，购买/抛竿/小游戏/出售/F5/F9均真实输入，鱼竿鱼金币不注入。实际旧Step15v1复制到隔离槽读取；不写用户正式存档。

真实小游戏截屏：[491×262](Minigame-491x262.png)、[640×360](Minigame-640x360.png)、[960×540](Minigame-960x540.png)。[旧新对照](GAMEPLAY_BEFORE_AFTER.png)为实际Game View；完整四向图均在本目录。人工试玩与听感：NOT TESTED。完整旧步骤人工重玩：NOT TESTED，旧算法/资产保护另有SHA审计。

最短复测：启动Builds/Step17-Windows/Step17.exe→海滩鱼店E进门/柜台E，Buy第二页买100G原木竿→出门走到岸边，数字1–8选竿，朝清水左键→!时Space→正常/疲劳收线，预警/挣扎松开→鱼进原包，回店Sell→F5，重启F9。Esc随时取消；活跃时E/G/切槽/I/J/F5/F9不能干扰。

## 8. 限制与后续优化

水壶源图Up索引2/3仍向右喷水（精确裁切见映射），沿用原图并记录，未AI重绘；行走金发与工具偏棕金源色差保留。动画示意鱼不代表结算鱼。鱼名为游戏暂定名称，无生物学分类承诺；普通鱼形图标来自Aquarium Fishes。池塘暂代河流淡水池，无季节禁钓。鱼线为极简两点LineRenderer，难鱼平衡仍需人工试玩；所有9鱼同一数值算法，未开发复杂物理或自动存半程状态。


> 2026-10-25 后续行走调整：当前16张Walk帧已改用Rival.png左侧女角色；工具/钓鱼不变。本页原行走映射与旧预览作为Step17历史记录，当前坐标及短序列见 [Rival行走](../RivalWalk/README.md)。
