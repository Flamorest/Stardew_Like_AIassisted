# Step19：NPC A*、动态障碍与最小 FSM

## 1. 本步目标与边界

保留原四人，在真实半岛 Grid 上共享导航缓存，用四邻接曼哈顿 A* 行走；对话暂停/恢复、不可达等待、建造障碍和静默读档接入原日程。无新 NPC/地图/动作/物品、室内寻路、群体避让、行为树、NavMesh 或第三方包。

## 2. 与前序步骤的联系

Step10 原 NpcInteractable/Profile/关系/每日赠礼和共享 NpcDialogueUI；Step11 原 NpcGridPath 可站规则、三时段坐标、Kinematic MovePosition、四向帧/脚底；Step12 原单玩家/三个 Additive 房间；Step14 原天气 shelter；Step15 同一 v1 状态/暂停恢复顺序；Step18 原合法放置区/实体定义/占格与箱台。原 BFS **替换为 A***，NpcGridPath 构造与 CanStand/CanWalk/FindPath 保留供旧 Editor 工具，不另起调度器。

## 3. 模块与流程

```text
HourChanged / DayChanged / WeatherChanged
  → NpcScheduleMover 选原 schedule/shelter
  → 共享 GridPathfinder A* → 每人缓存相邻格路线
  → FixedUpdate Capsule.Cast + MovePosition → 原 Sprite / FootSorting
原 E / NpcDialogueUI 开关 → Talking → 关闭按最新目标重算
Placement 成功放拆 / Resource 阶段变化 → obstacleVersion
  → 只校验未来路线；无路等待者/受阻路线按 .3s 节流重算
F9 → 日期/天气/经营/资源/房间/放置物 → 导航刷新 → NPC 实际位置/重算 → 通知/解锁
```

FSM 为 Idle（等待节流）、Moving（Walking=1 旧测试兼容别名）、Acting（到点原站立帧）、Talking、Blocked。不可达不每帧重算、不刷 Warning；等待日程/障碍变化。玩家临时挡路仍由原 Capsule.Cast 等待，离开后续行；NPC 彼此不做群体避让。

BFS 用队列按层扩展；A* 用 g=已走步数、h=到目标曼哈顿距离、f=g+h、Open/Closed 与 cameFrom 回溯。例如 5×5 图的 x=2、y<4 墙，(0,0)→(4,0)最短仍为12步；A* 先选择 f 最小的候选。两者都能找到该等成本最短路，当前真实入口只有 A*。

## 4. 文件与可调参数

唯一新运行时文件 `Scripts/NPC/GridPathfinder.cs`；改原 NpcGridPath/NpcScheduleMover/NpcDialogueUI、PlacementController、GatherableResource、SaveSystem。四人共用一个 `Step19_OutdoorNavigation`，明确引用原 Grid/Ground/GroundDetails/Board、Default 障碍层、58资源和原 Placement。

保留 moveSpeed=2.5、FPS=7、schedule[3]/shelter/homeCell/四向帧；新增 maxGoalSearchRadius=3、repathCooldown=.3s、waypointTolerance/targetTolerance=.005，与原格中心精度一致。四人的 Capsule 均 .65×.4、offset(0,.2)，导航外接框额外 .04 净空。改变尺寸/地图/实体层后需重新核验共享包络；配置与阻挡规则见 NAVIGATION_MAP。

## 5. 后续交付接口

`GridPathfinder.FindPath(start,goal,radius)` 返回相邻格列表/空；`CanWalk` 读取缓存；`ObstacleVersion` 表示导航变化；`RefreshAfterRestore` 静默重建；Queries/WorstQueryMilliseconds 仅轻量计数。Step20 可复用 A* 算法和坐标/实体占用规则；体型不同的动物不能直接假定居民净空适用，动物觅食/返回等决策不应混入居民三时段/对话关系。

## 6. 跨 Step 修改影响

SaveData.cs **字节未改**，v1 全字段和稳定 ID 保留；路径、Open/Closed、临时 FSM 不入 JSON。SaveSystem 只在资源/建造恢复完后加一次导航刷新。原 NewDay 的回家瞬移改成从实际位置规划晨间目标，交谈跨日仍保持停止；这是本步明确的行为变化，homeCell 留作历史配置。原 UI 开关加针对性事件；原资源只在 Whole→Stump/Removed 通知几何变化，RestoreState 不发采集事件。Placement 放拆不改合法性/扣除/回收/范围，退出时兼容 Canvas 先销毁的生命周期。

## 7. 验证与最短操作

打开 `Assets/Scenes/Peninsula_Game.unity` → Play → 沿路到海滩观察四人；默认06/12/18三时段，A 下午走向林缘。靠近面对移动者按 E，话题/赠礼/任务照旧；Esc 关闭后继续最新目标。F5 → 让 NPC 继续走 → F9，回到保存的中途位置再行走。Editor 原 Step14 Preview 可切晴雨雪。

可选自动绕障入口：`Tools > Farm Lab > Step19 > Run isolated Play verification`。会进入 Play、使用独立 Logs/Step19/PlayFixture 槽、暂停测试时钟、准备临时农场目标和材料，并执行完整输入验收，结束退出 Play；请勿同时手动输入。此夹具不改正式日程/场景存档。原四人的正常路线**不天然经过建造区**，不能在海滩违规建造来演示。

API 40、主 Play 56、边界 Play 36、原建造边界 40、钓鱼回归 83、Windows 22项通过（合计 277）。以 VALIDATION 和原日志最终状态为准；自动输入/夹具不等于人工试玩。

## 8. 限制与后续优化

仅室外96×80、四邻接/等成本；不做 NPC 室内移动、碰撞推挤、动态成本、回家睡觉演出。被占目标只在3格内找可站点；可站但断连的目标保持 Blocked，障碍/时段变化后再试。场景外手工运行时移动未接事件的建筑，不会自动更新缓存；应显式 RefreshAfterRestore 或添加针对性更新入口。旧 Step18 建造区、不能旋转/地毯叠家具的限制保持。人工长时手玩/听感 NOT TESTED。
