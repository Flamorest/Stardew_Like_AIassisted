# Step17P 交付

修改原运行时FishingController.cs、FishingUI.cs；PlayerToolController仅更正时序注释。新增Editor/Step17Polish两个原生Setup/回归脚本和Tools/Step17Polish证据工具。没有新增运行时架构。

原生资产修改仅四个WateringCan Clip及主场景的钓鱼UI、表现配置/水花引用。所有角色Sprite/源PNG/meta、Walk/Idle/其余36个Clip/Controller、九鱼配置/物品/商店、室内与经营存档算法保护不变。4个水壶Clip：0.8秒、0.28秒唯一接触；其他工具0.4秒。精确实测与保护清单见VALIDATION.md和根Logs/Step17Polish/Audit.json。

已完成先工具后钓鱼的分阶段验收，真实自然输入海边/池塘各捕获、原鱼店购买/售卖、新旧JSON v1、九鱼三策略多频率、两箱/掉落/满包、取消/断线/逃走、忙碌/跨日/睡觉及三个室内回归。Windows非Development另建Builds/Step17Polish-Windows，实际启动/重启验证；旧包保留。人工试玩/听感NOT TESTED。

对照与时序见ANIMATION_TIMING.md（四向生产Sprite改前/改后短序列和有效操作图）及FISHING_POLISH_NOTES.md（实际UI改前改后与三状态/三视口）。Up水壶源动作仍待美术修正，已按任务书保留方案说明，不伪称方向已修好。

最短复测：Editor F8准备水壶→四向浇水与快速连点→检查原三工具利落；新游戏鱼店100G买竿→海边左键/!时Space→观察金色预警松线、绿色疲劳收线→获鱼/售鱼/F5→重启F9。检查491/640/960窗口以及Esc取消。详细入口和八节说明见README。
