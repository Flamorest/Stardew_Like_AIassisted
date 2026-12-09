# Step 05：游戏时间、日历与睡觉

## 1. 本 Step 的目标与边界

在同一个 `Peninsula_Game.unity` 中增加唯一 GameTime、农舍门前 E 睡觉、时间日历 HUD、跨天淡入淡出和轻量昼夜色调。默认 Year 1 / Spring 1 / 06:00，现实 1 秒推进游戏 10 分钟，每季 28 天。

本步没有天气、室内场景、作物成长、NPC 日程、资源跨天重生或存档。Step04 资源的当前采集结果与 Step02 地面物品都保留到当前 Play 会话结束，不因睡觉或日期改变自动复原/删除。

## 2. 与前一步的联系

| 来源 | 复用 |
|---|---|
| Step00 | 原农舍 Prefab 实例/门口美术与 Collider、玩家移动、相机、地图、Grid 和排序 |
| Step01 | 同一 Step01_InventoryUI Canvas、EventSystem、LegacyRuntime 字体、深绿/金色面板、背包/快捷栏 |
| Step02 | 原 WorldItemSpawner、WorldItem、自动拾取及 G/Shift+G；日期事件不清理物品 |
| Step03 | 原 `IInteractable.Interact(InteractionUI)` 与 PlayerInteraction 的唯一 E 检测；NPC 对话、工具和 GridToolHit 不修改 |
| Step04 | 原 58 个 GatherableResource 的 HP、树桩和掉落；不修改组件、不订阅日期事件来复原资源 |

只新增本步脚本与 Game 场景对象，原五步的代码、Prefab、物品定义与原图不重建。Step00 基线场景和历史角色资源继续保留。

## 3. 本步模块与技术重点

```text
Time.deltaTime → GameTime.AdvanceTime(realSeconds) → 十分钟 tick
农舍 E → 原 PlayerInteraction → SleepInteractable → AdvanceToNextDay
                                       ↓
       完整日期/晨间时间 → SeasonChanged / DayChanged / TimeChanged / HourChanged
                                       ↓
               TimeHUD / DayTransitionUI / DayNightTint
                                       ↓
          Step06 每日生长 / Step11 日程 / Step14 季节（以后接入）
```

GameTime 用整数分钟和一个真实秒数余量。MinuteOfDay 是延长日：1440 表示当前游戏日的 00:00，1550 表示 01:50。Hour 对 24 小时取模；日期只在到达 endMinuteOfDay=1560 或睡觉时改变。到 02:00 的 tick 不先广播一个短暂的 02:00，而是直接广播次日 06:00。跨天清零余量，长帧也只结算这一次，不把剩余时间带入第二天。

事件均无参数，订阅者读取 GameTime 属性。普通 tick：TimeChanged，然后仅在显示小时改变时发 HourChanged。跨天先完成 year/season/day/minuteOfDay，再依次发：**SeasonChanged（仅跨季）→ DayChanged → TimeChanged → HourChanged（仅显示小时改变）**。因此晨间 06:00 睡到次日 06:00 仍有 DayChanged/TimeChanged，但不发没有小时变化的 HourChanged。AdvanceToNextDay 内的重入标志防止订阅回调递归跳天。

DayTransitionUI 订阅 DayChanged，先结算日期再播放 .22 秒淡入、.18 秒停留、.22 秒淡出，显示新日期。只暂停游戏时钟，玩家/世界没有修改 Time.timeScale 或永久输入锁；结束恢复之前的 IsPaused。SleepInteractable 在 IsTransitioning 时忽略重复 E，禁用过渡组件也会清除黑幕并恢复时钟暂停状态。

TimeHUD 与 DayNightTint 只在 OnEnable 和 TimeChanged 时刷新，没有每帧写文字或地图。17:00 起渐入暖色，18:30 后渐入冷蓝，20:00 到 02:00 保持 alpha=.28 的夜色，晨间透明。世界使用 Unlit，因此通过排序为 5 的独立 Overlay Canvas 着色；原背包/对话 Canvas 排序为 10，保持 UI 颜色与输入。

## 4. 关键资源与代码

| 路径/对象 | 作用与 Inspector |
|---|---|
| `Assets/Scripts/Time/GameTime.cs` / `Step05_GameTime` | secondsPerTick=1、daysPerSeason=28、wakeMinuteOfDay=360、endMinuteOfDay=1560；initialYear/Season/Day/Minute；只读运行状态属性 |
| `TimeHUD.cs` / `Step01_InventoryUI/Step05_UI` | 右上角 Year/Season/Day/HH:mm，字体与位置可编辑；在 BackpackPanel 前绘制，背包打开时可覆盖 HUD |
| `SleepInteractable.cs` / `Step05_SleepPoint` | 引用 clock/transition，半径 .3 的 CircleCollider2D Trigger，不阻路，没有新键盘轮询 |
| `DayTransitionUI.cs` / `Step05_UI` | 引用全屏 Step05_DayTransition CanvasGroup、日期文字；fadeSeconds/holdSeconds |
| `DayNightTint.cs` / `Step05_NightTone` | 唯一新增 Canvas，sortingOrder=5，无 GraphicRaycaster；sunsetMinute/nightMinute、duskColor/nightColor；Image.raycastTarget=false |
| `Assets/Editor/Step05/Step05Setup.cs` | `Tools > Farm Lab > Setup Step 05`，只补缺失组件/对象，不覆盖手工速度、HUD、门口位置或淡出参数 |
| `Step05Validation.cs` / `Step05PlayCheck.cs` | 数据/接线检查与真实 Input System、物理、uGUI、时间/过渡回归 |

`Clock.png` 实测 **131×59、索引色 PNG、透明通道范围 0..255，已有 14 个 Sprite**。它将半圆时段、固定木框、表格和天气小图拼在一起，整张不是可伸缩背景；本步沿用已有深绿金色面板，避免重切组合框和额外九宫格。原 PNG/.meta/Sprite ID 不动。

农舍门定位依据实际 Farmhouse Sprite：源 `Pelican Town (Spring).png` 中 128×144 的既有切片，门柱约 x14..33，中心 x24；通过实际 Sprite pivot/PPU 和实例 Transform 换算 X，Y 取现有农舍 Collider.bounds.min.y 再向外 .3 单位。默认门触发点约 (25.5,64.8)，但重跑不会把手工位置改回。原门旁有箱子，验证按实际 Collider 找门前可站的位置；没有移动箱子/房屋或生成室内。

## 5. 对后一步的交付接口

准确接口均在 `FarmLab.GameTime`：

```csharp
public int Year { get; }
public int Day { get; }
public int Hour { get; }
public int Minute { get; }
public int MinuteOfDay { get; } // 延长日分钟
public Season Season { get; } // Spring, Summer, Fall, Winter
public event Action TimeChanged, HourChanged, DayChanged, SeasonChanged;
public void AdvanceToNextDay();
public void AdvanceTime(float realSeconds);
public bool IsPaused { get; set; }
```

Step06 的简单订阅方式：

```csharp
void OnEnable() => clock.DayChanged += GrowAndDry;
void OnDisable() => clock.DayChanged -= GrowAndDry;
void GrowAndDry() { /* 此时 clock 已是新日期与晨间时间 */ }
```

农业工具继续订阅 `PlayerToolController.GridToolHit(ToolKind, Vector3Int)` 处理 Hoe/WateringCan，不能重新写左键或命中时序。Step11 可订阅 HourChanged/读取 Hour、Minute；Step14 订阅 SeasonChanged 后读取新季节。本步不移动 NPC 或换 Tileset。

Step15 将来可保存 Year/Season/Day/MinuteOfDay；MinuteOfDay 必须保留 24:00 后的延长日值，不能只保存取模后的 Hour。当前没有读档入口或 JSON 存档框架，恢复状态与统一通知策略留给存档步骤。

## 6. 跨 Step 依赖与修改影响

改变 TickMinutes、日结算时刻、季长或事件顺序，会影响未来作物生长、每日土壤、日程、季节和存档。未来订阅 DayChanged 时不要再调用一份日期推进；避免把时钟与 GatherableResource、FarmSystem 或 NPC 耦合。

IsPaused 只暂停本时钟；过渡会恢复原暂停状态，不暂停背包、物理、工具动作或拾取。时间加快后日期会更快变化；初始分钟、醒来与结束时间必须是十分钟倍数，结束时间采用延长日。配置错误由 Awake/Editor 检查报出。

背包遮住 HUD 是有意采用的简单布局，原背包位置不调整。昼夜 Canvas 在世界上方、旧 UI 下方，且不接收点击；更改排序或添加新 Canvas 时需复查。全屏跨天面板位于旧 Canvas 末尾，短时间覆盖所有画面，但不建立另一套 EventSystem。

Step04 资源不因 DayChanged 重生，Step02 物品不因跨天消失。重进 Play 才按既有场景恢复。不能用 Step00 Builder 或旧资源生成器覆盖 Game 场景。

## 7. 测试方式与真实完成状态

最短手测：进入 Game → Play，看 Year 1 / Spring 1 / 06:00 与每秒十分钟；走到农舍左侧真正门口朝上按 E，看新日期和短黑幕；再去海滩测试四名 NPC 的 E/Esc。约现实 84 秒到 20:00，看角色仍清晰、背包不被夜色染暗。I/Tab、F6/F7/F8、1–8、工具与 G/Shift+G 沿用。

原生接线/日历数据检查记录在 [VALIDATION.md](VALIDATION.md)，真实 Play 输入、睡觉、色调与前步回归见 [PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)。自动验收菜单为 `Run Step 05 complete acceptance`；临界日期只由 Editor 测试设置私有运行状态，再调用正常推进代码，没有运行时作弊按键。

Unity 6000.3.6f1 原生编译、**21 项 Editor/日历检查与 42 项真实 Play 检查通过**，包含两次 Play。主工程已打开，完整验证在同工程短路径副本完成；导出前确认主场景磁盘未并发变化，新脚本 GUID 已先对齐。测试副本不重建地图，最终只回写本步接线与报告。

已查看实际截图：[首个 tick 后的 HUD](TimeHUD_Play.png)、[夜色](Night_Play.png)、[夜间背包](Night_Backpack_Play.png)、[跨天过渡](DayTransition_Play.png)。截图中的 Year 2 来自临界日期测试，工程初始配置仍为 Year 1 / Spring 1 / 06:00。

批处理内置 Unity Search 索引初始化有越界记录，编译与玩法验收完成，日志在 `Logs/Step05-Play.log`。用户人工连续体验、多分辨率观感和独立构建未执行；自动化与截图查看不等于用户已人工验收。

## 8. 遗留问题与后续建议

本步是屏幕色调，不是灯光投影、天气、夜间光源或每物体着色；对话与物品 UI 保留原主题。没有室内、体力/睡觉费用、资源刷新、NPC 寻路或存档。

Step03 已记录的原画朝向问题仍保留：Pickaxe 朝左第三帧反向，Axe 背向侧挥，WateringCan 背向水花偏左。没有修改这些素材。多分辨率观感、连续动画和独立构建只有在实际执行后才能标记验证。
