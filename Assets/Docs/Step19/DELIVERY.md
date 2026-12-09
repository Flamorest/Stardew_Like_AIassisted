# Step19 交付

新增运行时：`Assets/Scripts/NPC/GridPathfinder.cs`（唯一共享网格/A*）。

修改运行时：`NpcGridPath.cs`（旧构造/API兼容、复用几何、实际BFS换A*）；`NpcScheduleMover.cs`（原日程/天气继续选目标，最小FSM/版本检查/对话恢复/跨日不瞬移）；`NpcDialogueUI.cs`（原开关事件）；`PlacementController.cs`（成功实体事务通知、批量恢复/生命周期）；`GatherableResource.cs`（碰撞阶段局部通知）；`SaveSystem.cs`（放置恢复后、NPC恢复前刷新共享导航）。没有 NPCMovement 文件，因为原 mover 已足够清晰。

新增 Editor：`Assets/Editor/Step19/{Step19Setup,Step19Input,Step19Check,Step19Boundary}.cs`。Setup 只新增一个根+导航组件、接四个原 mover 引用，不改原坐标/动画/UI/速度，已有时完全保留手调。历史 Setup 未执行。

主场景：`Assets/Scenes/Peninsula_Game.unity` 增量由 Unity Scene API 保存；任何旧对象不删除。保护原全部 PNG/meta/GUID、原 NPC Profile/Prefab、三个室内、原动画、SaveData v1。文件级/场景块审计见 `Logs/Step19/Audit.json`，构建缓存三份设置恢复到基线。

运行：打开原 Game 场景 Play，默认自主行走、E暂停/Esc恢复、原F5/F9；Windows产物 `Builds/Step19-Windows/Step19.exe`。普通运行不生成 QA 目标或物品。Windows探针只有显式 `-step19-probe` 参数才初始化，源码保存在 Tools/Step19/ReleaseProbe.cs.txt，仅隔离构建副本临时编译，未加入交付Assets。

参数在原四个 NpcScheduleMover Inspector；障碍新增需接 Placement 成功事务/Resource阶段变化或显式刷新。读档不保存路线，只恢复实际位置/面向和原业务。后续 Step20 可复用 A*，动物体型/决策须独立审核，不能直接复用居民关系/日程。

已知限制：户外、四邻接、同尺寸共享缓存、无群体避让/室内回家演出；正常路线不穿建造区；静态场景在运行时无事件手工移动后需显式刷新。人工长时试玩/听感 NOT TESTED。确切计数/最差查询耗时/失败历史以 VALIDATION 和原日志为准。
