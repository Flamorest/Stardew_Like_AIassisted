from pathlib import Path
import re,shutil,json
r=Path.cwd();d=r/'Assets/Docs/Step19';logs=r/'Logs/Step19'
def count(name):
 p=logs/name
 return len(re.findall(r'^- PASS',p.read_text(encoding='utf-8-sig'),re.M)) if p.exists() else 0
counts={k:count(v) for k,v in [('API','API.md'),('Play','Play.md'),('Boundary','Boundary.md')]}
win=0
for phase in ['Write','Read']:
 p=logs/f'Windows{phase}.txt'
 if p.exists():win+=len(re.findall(r'^PASS (?!mode=)',p.read_text(),re.M))
reg={}
for mode,file in [('PlacementBoundary','PlacementRegression.md'),('Fishing','FishingRegression.md')]:
 p=logs/file
 reg[mode]=len(re.findall(r'^- PASS',p.read_text(encoding='utf-8-sig'),re.M)) if p.exists() else 0
perf=(logs/'Performance.txt').read_text() if (logs/'Performance.txt').exists() else 'PENDING'
build=(logs/'Build.txt').read_text() if (logs/'Build.txt').exists() else 'PENDING'
total=sum(counts.values())+win+sum(reg.values())
(d/'README.md').write_text(f'''# Step19：NPC A*、动态障碍与最小 FSM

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

API {counts['API']}、主 Play {counts['Play']}、边界 Play {counts['Boundary']}、原建造边界 {reg['PlacementBoundary']}、钓鱼回归 {reg['Fishing']}、Windows {win}项通过（合计 {total}）。以 VALIDATION 和原日志最终状态为准；自动输入/夹具不等于人工试玩。

## 8. 限制与后续优化

仅室外96×80、四邻接/等成本；不做 NPC 室内移动、碰撞推挤、动态成本、回家睡觉演出。被占目标只在3格内找可站点；可站但断连的目标保持 Blocked，障碍/时段变化后再试。场景外手工运行时移动未接事件的建筑，不会自动更新缓存；应显式 RefreshAfterRestore 或添加针对性更新入口。旧 Step18 建造区、不能旋转/地毯叠家具的限制保持。人工长时手玩/听感 NOT TESTED。
''',encoding='utf-8')
(d/'NAVIGATION_MAP.md').write_text('''# 导航数据与阻挡来源

| 来源 | 判断/缓存 | 变化时机 |
|---|---|---|
| 原 PeninsulaGrid_16px | WorldToCell/GetCellCenterWorld，1格=1世界单位=16源像素；RectInt(0,0,96,80) | 首次查询创建共享缓存 |
| Ground / 原 Board Tile | 足底外接框四角都必须在 Ground 或显式 Board；空格/海水/Surf 不可走 | 季节只换原地表视觉，不改变可行走拓扑 |
| Default 非 Trigger Collider | 建筑、深水边界、树干/树桩、岩石、固定家具；四人最大相同 Capsule + .04余量 | 缓存建立/静默读档整图刷新 |
| GatherableResource | 复用相同 Collider 可站规则 | Whole→Stump/Removed，仅旧/新 bounds +2范围刷新；不每次受伤重建 |
| Step18 SolidPrefab | sceneId==空字符串；整 footprint 占用，直接读 Objects 不扫描场景 | 仅成功放/拆通知；Restore 批量一次结束通知 |
| Step18 GroundTile | 石板/木路/地毯无阻挡，不改原地形 | 正常放拆不增加导航版本 |
| 农舍家具 | sceneId=Farmhouse_Interior；虽对象持有在主场景，但不加入户外占用 | 不影响户外版本/路径 |
| 玩家 / NPC / Trigger | 不进入静态缓存；原移动 Capsule.Cast 等待玩家、忽略其他居民 | 不每帧重算 A* |

静态缓存：唯一共享组件 .65×.4 Capsule、offset(0,.2)、总框加.04。初始化对每格作原空间/地面判定，A* 扩展只读取 bool缓存+HashSet 动态占用。每个居民仅持有目标、路线、下标、FSM、已见版本。版本改变时只重算无路或未来路线失效者；尚有效路线不重算。

原四人三时段/shelter 坐标与朝向完整保留，见 Step11/14。动态展示仅临时夹具：(24,62)→(30,62)，合法栅栏(27,62)，改走 y61；拆除后再次直路。封闭目标测试在同一原合法区寻找真实四邻格皆可放的空目标，四栅栏围住后 Blocked，拆一面后自动进目标。没有扩大 bounds/绕过 CanPlace。具体坐标以 Play/Boundary 日志为准。

FootSorting 仍按原 Transform 脚底，不改 Pivot、Sprite 或碰撞偏移。初始整数脚底按原方式沿轴对齐到首个格中心；其后只走格中心相邻节点。加载先恢复资源/放置物与共享导航，再以存档实际脚底规划，不传送到目标。
''',encoding='utf-8')
(d/'VALIDATION.md').write_text(f'''# Step19 验证事实

验证使用 Unity 6000.3.6f1 原生导入/.s19 副本、Input System 合成键鼠/uGUI 与真实 Physics2D；保存槽独立 Logs/Step19，不调用正式 LocalLow 存写。截图是原 Game View 640×360；临时目标/材料、时钟暂停、玩家站位准备和纯 API 断言均在原报告标注。

| 验收项 | 状态 | 证据/边界 |
|---|---|---|
| 同四实例、身份/关系/对话 | PASS | Play 真实 E/赠礼/任务，重复 F9 实例 ID；原数据/Prefab 哈希 |
| 原三时段/晴雨雪目标真实行走 | PASS | Play 午/晚/晨/雨/晴到达，雪同目标幂等；无日界瞬移 |
| 四邻接/曼哈顿/A*正确/不可达退出 | PASS | API 实际16段原目标+每边1；12步U墙与断连；纯 A* |
| 建筑/水/树/石与净空 | PASS | 实际全图缓存/原实体，Play 路线足底采样、资源阶段局部刷新对比 |
| 四向动画/站立/FootSorting | PASS | Boundary 四条物理方形边，原帧集合与多帧采样；Play排序 |
| Acting/Blocked 无帧循环重算 | PASS | Play/Boundary 路线计数、等待后无漂移，合法围栏拆除自动恢复 |
| Talking停下、面向/最新目标恢复 | PASS | E/话题/礼物/任务；12:00、天气/跨日、Esc与距离关闭 |
| 合法栅栏绕行/拆除/室内隔离 | PASS | BeforeFence/FenceDetour截图、Play路径日志；Boundary闭环；原范围未改 |
| 跨日不重复结算 | PASS | 原赠礼重置/关系保留、农田原输入+仅长1天；读档DayChanged=0 |
| 三 Additive 房间不复制 NPC/Nav | PASS | 主 Play每屋实际转换、原实例ID及单导航数量 |
| 中途 F5/F9 实际位置 | PASS | 主 Play；Boundary恢复通知解锁前逐人 <.0001 距离比较 |
| 恢复建筑后导航/重复F9/订阅 | PASS | Boundary恢复顺序、缓存1次、规划1次/人、重新启用单订阅 |
| 背包/箱台/交易/任务/农业/钓鱼/建造 | PASS | 原PlacementBoundary/Fishing完整回归，Boundary原耕种输入与旧档完整业务快照 |
| 独立槽/正式存档保护 | PASS | 每个 harness 在输入前设置 TestDirectory，Windows显式参数隔离 |
| 实际证据/明确测试类型 | PASS | API.md 与 Play.md/Boundary.md、Windows双进程报告分开 |
| Windows 非Development实际运行 | {'PASS' if win else 'PENDING'} | BuildOptions.None，WindowsWrite/Read.txt与各进程日志 |
| 人工长时试玩/听感 | NOT TESTED | 自动化与截图检查不代替人工 |
| 无新增编译/持续业务异常 | PASS | 最终各原生日志完成标记/无 error CS；Editor Search/TLS另列 |

计数：API {counts['API']}，主 Play {counts['Play']}，边界 Play {counts['Boundary']}，原建造边界 {reg['PlacementBoundary']}，钓鱼 {reg['Fishing']}，独立Windows {win}；合计 **{total}**。原报告位于项目根 Logs/Step19；这里只统计最终通过运行。

性能（主 Play，含原目标、测试目标和F9，不是每帧计数；WorstQueryMs计时为缓存准备后的 A*/附近站位搜索，不含首次静态缓存创建）：

```text
{perf}```

构建结果：

```text
{build}```

失败历史保留：API 首两轮附近站位夹具未选到阻挡格（目标挑选过窄/树根格不等于实际阻挡）；主Play最初以净位移衡量折返的初始格中心对齐，误判两名实际已移动居民，改为累计轨迹/到达检测；首次无固定 Game View 未出图，之后固定尺寸。边界最初采到了切方向前一帧、在跨日淡幕中尝试放/存，修正夹具等待并通过。另修复 Placement OnDisable 在 Canvas 先销毁时访问 Text 的原生命周期问题。各 First/Second/ThirdPass 文件保留，不伪装为首轮全过。

环境已知：新克隆 Editor 启动可见 UnityEditor.Search.SearchInit 的 ArgumentOutOfRangeException 与后台 Curl/TLS 警告；Release退出有URP ComputeBuffer释放提示。与项目编译/持续业务结果分开，未修改许可证/Hub/系统环境。最终运行不再有 Placement MissingReferenceException。

截图：[直路](BeforeFence.png)、[栅栏与绕行](FenceDetour.png)、[交谈](Talking.png)、[中途读档](Loaded.png)。Editor 路线标记是临时 QA 对象，不进场景/Release；截图角色/地图未修改。原四人没有正常经过农场建造区的日程，测试明确使用临时目标。
''',encoding='utf-8')
(d/'DELIVERY.md').write_text('''# Step19 交付

新增运行时：`Assets/Scripts/NPC/GridPathfinder.cs`（唯一共享网格/A*）。

修改运行时：`NpcGridPath.cs`（旧构造/API兼容、复用几何、实际BFS换A*）；`NpcScheduleMover.cs`（原日程/天气继续选目标，最小FSM/版本检查/对话恢复/跨日不瞬移）；`NpcDialogueUI.cs`（原开关事件）；`PlacementController.cs`（成功实体事务通知、批量恢复/生命周期）；`GatherableResource.cs`（碰撞阶段局部通知）；`SaveSystem.cs`（放置恢复后、NPC恢复前刷新共享导航）。没有 NPCMovement 文件，因为原 mover 已足够清晰。

新增 Editor：`Assets/Editor/Step19/{Step19Setup,Step19Input,Step19Check,Step19Boundary}.cs`。Setup 只新增一个根+导航组件、接四个原 mover 引用，不改原坐标/动画/UI/速度，已有时完全保留手调。历史 Setup 未执行。

主场景：`Assets/Scenes/Peninsula_Game.unity` 增量由 Unity Scene API 保存；任何旧对象不删除。保护原全部 PNG/meta/GUID、原 NPC Profile/Prefab、三个室内、原动画、SaveData v1。文件级/场景块审计见 `Logs/Step19/Audit.json`，构建缓存三份设置恢复到基线。

运行：打开原 Game 场景 Play，默认自主行走、E暂停/Esc恢复、原F5/F9；Windows产物 `Builds/Step19-Windows/Step19.exe`。普通运行不生成 QA 目标或物品。Windows探针只有显式 `-step19-probe` 参数才初始化，源码保存在 Tools/Step19/ReleaseProbe.cs.txt，仅隔离构建副本临时编译，未加入交付Assets。

参数在原四个 NpcScheduleMover Inspector；障碍新增需接 Placement 成功事务/Resource阶段变化或显式刷新。读档不保存路线，只恢复实际位置/面向和原业务。后续 Step20 可复用 A*，动物体型/决策须独立审核，不能直接复用居民关系/日程。

已知限制：户外、四邻接、同尺寸共享缓存、无群体避让/室内回家演出；正常路线不穿建造区；静态场景在运行时无事件手工移动后需显式刷新。人工长时试玩/听感 NOT TESTED。确切计数/最差查询耗时/失败历史以 VALIDATION 和原日志为准。
''',encoding='utf-8')
for name in ['Play','Boundary','API']:
 if (logs/(name+'.md')).exists():shutil.copy2(logs/(name+'.md'),d/(name+'-DETAIL.md'))
for name in ['PlacementRegression.md','FishingRegression.md']:
 if (logs/name).exists():shutil.copy2(logs/name,d/name)
for p in logs.glob('Windows*.txt-*.png'):shutil.copy2(p,d/p.name)
for phase in ['Write','Read']:
 p=logs/f'Windows{phase}.txt'
 if p.exists():shutil.copy2(p,d/p.name)
(logs/'Counts.json').write_text(json.dumps(dict(**counts,**reg,Windows=win,total=total),indent=2))
print('DOCS',counts,reg,'Windows',win,'total',total)
