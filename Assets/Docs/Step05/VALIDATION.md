# Step 05 原生 Editor / 数据验证

Unity 6000.3.6f1 / 2026-10-22 14:16:02Z UTC

- PASS: Unique clock and five configured components
- PASS: One original EventSystem and only one additional Canvas for world tint
- PASS: HUD is behind backpack; all new graphics pass pointer input
- PASS: Sleep reuses IInteractable with a nonblocking trigger near measured front door
- PASS: Door has a clear reachable player stance
- PASS: Valid fade/tint parameters
- PASS: Fractional real-second remainder does not tick early
- PASS: Default one real second = ten minutes; ordinary tick has no day/season event
- PASS: Inspector speed .25 seconds produces four ten-minute ticks
- PASS: 09:50 -> 10:00 emits TimeChanged and one HourChanged
- PASS: 23:50 -> 00:00 stays on current Day 7
- PASS: 01:50 -> next day 06:00 exactly once even after a long frame
- PASS: Next day clears accumulated remainder
- PASS: Spring 28 -> Summer 1; completed date visible; Season/Day/Time/Hour order
- PASS: Winter 28 Year 1 -> Spring 1 Year 2
- PASS: Reentrant day callback cannot advance twice
- PASS: Paused seconds are not banked for catch-up
- PASS: Configurable season length completes four seasons and one year
- PASS: Invalid clock speed reports a clear configuration error
- PASS: Repeated Setup preserves edited speed, fade, HUD and sleep position without duplicates
- PASS: Inventory references and all 58 gatherable resources retained

## 导出保护与执行环境

- PASS: 原有 127 个 PNG、331 个 .meta、所有旧脚本/物品/Prefab/Packages/ProjectSettings 与基线场景逐字节不变。
- PASS: 原场景全部对象保留，110 个原 Transform 不变，既有 Prefab 属性覆写/父节点/来源引用全部保留。
- PASS: 原有 Assets/Packages/ProjectSettings 文件仅修改 Game 场景；根 README 追加导航；新脚本 GUID 先对齐，新源码与已测试副本逐字节一致。
- PASS: 主场景磁盘 Hash 未并发变化后才回写；已有 UI 与资源采集/物品状态规则不改。

完整验证在同一工程的 .s5 副本执行，使用本机已有 Unity 与 PackageCache。21 项原生数据/接线检查、42 项真实 Input System/Animator/物理/uGUI Play 检查通过，执行两次 Play，返回并退出验证 Editor。

批处理启动/重载期间 UnityEditor.Search.SearchDatabase.IndexationOnStartup 出现 ArgumentOutOfRangeException；编译与玩法检查完成。保留原日志 Logs/Step05-Play.log；未修改授权、Unity Hub、.NET 或证书。未将这些内置索引异常归为项目功能通过项，也不声称 Editor Console 零异常。

实际查看了 TimeHUD_Play、Night_Play、Night_Backpack_Play、DayTransition_Play 四张 Game 截图；HUD 可读、夜色可见、原背包明亮、过渡显示新日期后消失。用户人工连续体验、多分辨率与独立构建为 NOT TESTED。
