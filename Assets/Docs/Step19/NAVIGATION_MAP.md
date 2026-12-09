# 导航数据与阻挡来源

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
