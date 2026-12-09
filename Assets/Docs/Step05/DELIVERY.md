# Step 05 交付

新增五个运行时脚本：GameTime、TimeHUD、SleepInteractable、DayTransitionUI、DayNightTint；新增 Step05Setup / Validation / PlayCheck。只增量修改 Game 场景，原 Step00–04 运行时脚本、场景对象、角色/物品/Prefab、Clock.png 和旧 Sprite/GUID 不改。

默认每秒十分钟、28 天一季、02:00 跨天到次日 06:00；00:00–01:50 日期不变。农舍睡觉继续走原 PlayerInteraction/IInteractable，切换期间重复 E 不跳两天。HUD 用旧主题，夜色 Canvas 位于世界上方、旧 UI 下方，无射线拦截。

Unity 6000.3.6f1 原生编译、21 项 Editor/数据检查、42 项真实 Play 检查全部通过。验证包含默认/修改速度、午夜/日末、跨季跨年、事件就绪/顺序、实际门前 E、防重复、过渡清除、昼夜 HUD/背包点击、采集/掉落拾取、G/Shift+G、四方向/相机/海水/海滩路线、四 NPC 对话，以及重启 Play 复原。

主编辑器保持打开，最终原生导入与 Play 在同工程短路径验证副本执行；脚本 GUID 对齐并在确认原场景无并发磁盘修改后回写。实际四张 Game 截图已检查；初始 06:00 由 Play 检查确认，HUD 截图记录首 tick 后的 06:10。临界日期测试截图中的 Year 2 不代表项目初始配置。

批处理 UnityEditor.Search 索引初始化有越界异常记录，未阻断编译或玩法检查，见 VALIDATION 和 Logs/Step05-Play.log。用户人工连续体验、多分辨率观感与 Windows 独立构建未验证。原 Step03 美术朝向问题继续保留。

最短操作：重新打开 Peninsula_Game → Play → 看时钟 → 农舍左侧门口朝上 E → 看次日和短黑幕 → 去海滩 E/Esc 对话。自然经过约 84 秒到 20:00 可看夜色；背包/工具/丢弃沿用原按键。

Step06 订阅 `GameTime.DayChanged` 处理生长/土壤，并订阅 `PlayerToolController.GridToolHit(ToolKind, Vector3Int)` 处理 Hoe/Can。Step11 用 HourChanged，Step14 用 SeasonChanged；本步不实现资源重生、农业、NPC 日程或存档。
