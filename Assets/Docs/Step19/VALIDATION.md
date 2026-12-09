# Step19 验证事实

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
| Windows 非Development实际运行 | PASS | BuildOptions.None，WindowsWrite/Read.txt与各进程日志 |
| 人工长时试玩/听感 | NOT TESTED | 自动化与截图检查不代替人工 |
| 无新增编译/持续业务异常 | PASS | 最终各原生日志完成标记/无 error CS；Editor Search/TLS另列 |

计数：API 40，主 Play 56，边界 Play 36，原建造边界 40，钓鱼 83，独立Windows 22；合计 **277**。原报告位于项目根 Logs/Step19；这里只统计最终通过运行。

性能（主 Play，含原目标、测试目标和F9，不是每帧计数；WorstQueryMs计时为缓存准备后的 A*/附近站位搜索，不含首次静态缓存创建）：

```text
NPCs=4
Queries=47
WorstQueryMs=10.901
StaticBuilds=3
PerNpcPlans=16,10,10,10
```

构建结果：

```text
Succeeded
errors=0
bytes=386410067
BuildOptions=None
```

失败历史保留：API 首两轮附近站位夹具未选到阻挡格（目标挑选过窄/树根格不等于实际阻挡）；主Play最初以净位移衡量折返的初始格中心对齐，误判两名实际已移动居民，改为累计轨迹/到达检测；首次无固定 Game View 未出图，之后固定尺寸。边界最初采到了切方向前一帧、在跨日淡幕中尝试放/存，修正夹具等待并通过。另修复 Placement OnDisable 在 Canvas 先销毁时访问 Text 的原生命周期问题。各 First/Second/ThirdPass 文件保留，不伪装为首轮全过。

环境已知：新克隆 Editor 启动可见 UnityEditor.Search.SearchInit 的 ArgumentOutOfRangeException 与后台 Curl/TLS 警告；Release退出有URP ComputeBuffer释放提示。与项目编译/持续业务结果分开，未修改许可证/Hub/系统环境。最终运行不再有 Placement MissingReferenceException。

截图：[直路](BeforeFence.png)、[栅栏与绕行](FenceDetour.png)、[交谈](Talking.png)、[中途读档](Loaded.png)。Editor 路线标记是临时 QA 对象，不进场景/Release；截图角色/地图未修改。原四人没有正常经过农场建造区的日程，测试明确使用临时目标。
