# Rival 行走验证

2026-10-25。实际修改仅16张Walk派生PNG及说明文档；1368份既有meta、全部Clip/Controller、场景与运行时C#、工具/钓鱼160张帧保持字节一致。原Rival.png未改。完整结果在Logs/RivalWalk/Audit.json。

## 原生Play回归

复用Step17现有动画回归，在独立Unity副本中真实Input System/uGUI/物理执行，130 PASS、0失败。报告见[完整逐项结果](PLAYMODE_VALIDATION.md)。包括四向行走/停步、四工具×四向有效/无效操作及动作锁/一次命中、原树石/农田行为，以及四类钓鱼阶段的各向Animator姿势。后者是动画夹具，不冒充新一轮自然钓鱼。测试注入工具、摆位、临时目标和暂停日历均为夹具。

![向下实拍](New-Walk-0.png)

![向右实拍](New-Walk-1.png)

![向上实拍](New-Walk-2.png)

![向左实拍](New-Walk-3.png)

源行走已自带收/迈/收/另一脚迈，无需前次非AI腿像素重排。正式四帧循环、脚底对齐见[Rival-Walk.gif](Rival-Walk.gif)。

## Windows

单独构建Builds/RivalWalk-Windows/RivalWalk.exe，x64、BuildOptions.None、非Development；旧Step17包保持为历史产物。复用Step17可选QA探针，仅在明确命令行参数时创建；普通启动不创建测试对象。两个真实进程的购物/抛竿/空格小游戏/F5/F9/售鱼/旧v1恢复测试使用Logs/RivalWalk/WindowsFixture隔离槽，未写用户正式存档。仅摆位与暂停日历为API夹具，不注入鱼竿/鱼/金币。

### Write 原始结果

```text
PASS mode=write
PASS Non Development Release
PASS Fresh default300G/empty bag
FIXTURE: doorway/counter/shore positioning and paused calendar only; no rod/fish/coins injected. Inputs and fishing solver are real.
PASS Real E door+counter opens shop
PASS Ordinary new-game shop purchases rod100G
PASS Actual left click casts at original sea
PASS Actual bite window appears
PASS Actual Space opens tension/distance game
PASS F5 Busy while fishing
PASS F9 Busy while fishing
PASS Real reel/slack catches exactly1 fish
Catch_s=10.88399
fish=fish_sea_silver
PASS Actual F5 saves rod+fish in JSONv1
PASS Original2 AudioSources/one player/31 registered IDs
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/RivalWalk/WindowsFixture\save_01.json
Unity=6000.3.6f1

```

### Read 原始结果

```text
PASS mode=read
PASS Non Development Release
PASS Fresh default300G/empty bag
FIXTURE: doorway/counter/shore positioning and paused calendar only; no rod/fish/coins injected. Inputs and fishing solver are real.
PASS New-process F9 restores200G/rod/fish, no live fishing
PASS Postload movement works
PASS Real E door+counter opens shop
PASS Postload actual fish sale exact configured price
PASS Original J journal works after load
PASS Post-sale F5 succeeds
PASS Repeat F9 does not duplicate fish/reward
PASS Actual legacy Step15v1 loads in Release
PASS New version1 returns after legacy load
PASS Original2 AudioSources/one player/31 registered IDs
slot=C:\Users\sunsh\Desktop\Yan_SecondS\Portflio\StardewVal_Like/Logs/RivalWalk/WindowsFixture\save_01.json
Unity=6000.3.6f1

```

## 测试边界

人工试玩与听感：NOT TESTED。首次全新副本导入时Unity Editor Search索引发生一次ArgumentOutOfRangeException（UnityEditor.Search.SearchInit栈），未中断130项Play测试；构建/后续导入另有日志。没有玩法代码异常或C#编译错误。全部源动作保留，水壶既有源图瑕疵沿用，不在本次更改范围。
