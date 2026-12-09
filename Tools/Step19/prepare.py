from pathlib import Path
import hashlib,json,shutil
r=Path.cwd();out=r/'Logs/Step19';out.mkdir(parents=True,exist_ok=True)
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
baseline={p.relative_to(r).as_posix():h(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (r/folder).rglob('*') if p.is_file()}
assert not (out/'Baseline.json').exists(),'Preflight already recorded'
(out/'Baseline.json').write_text(json.dumps(baseline,indent=2))
d=r/'Assets/Docs/Step19';d.mkdir(parents=True,exist_ok=True)
shutil.copy2('C:/Users/sunsh/Downloads/Step19_NPC_AI_Pathfinding_Codex.md',d)
(d/'AUDIT.md').write_text('''# Step19 实现前审计（2026-10-29）

已阅读根 README / ARCHITECTURE / INTERFACE_CONTRACT，Step10/11/12/14/15/18 README、Step15 SAVE_STATE_MAP，以及实际 NPC、Weather、Save、Placement、Interior、Resource 脚本。此文件先于运行时代码修改创建。

## 实际机制和差异

- `NpcGridPath` 是普通 C# 类：每个 mover 各自持有一份；Ground 或明确 Board Tile + Capsule 外接框/.04余量/四角地面 + Physics2D 实体过滤；FindPath 当前是四邻接 BFS，扩展每一格都会重复 Physics 查询。不存在完全无寻路的问题。
- `NpcScheduleMover` 管三时段 ScheduleEntry、shelter/WeatherChanged、HourChanged/DayChanged，FixedUpdate 按轴 Kinematic MovePosition + Capsule.Cast；Update 直接原四向 Sprite 数组，FootSorting 不改。旧 FSM Idle/Walking/Talking，撞静态最多重算一次，失败警告一次；没有建造变化通知。
- 原 `NewDay` 传送 homeCell。本步遵照任务书的真实行走要求改为从当前位置规划新晨间目标，保留 homeCell 配置但不再日界传送；不改任何 schedule/shelter 坐标、朝向或速度。
- 原共享 `NpcDialogueUI` 当前由 mover 轮询 IsOpen/Current；增加该 UI 的针对性开关通知，使停止/最新目标恢复明确发生在原 UI 生命周期。
- Step15 实际只存 NPC id/position/facing/关系/送礼日期，**没有保存 CurrentPeriod 或路径/FSM**。已有 RestoreMotion 不回家；保留 v1 和原 DTO 全部字节，先资源/房间/放置物，再刷新共享导航，最后恢复 NPC 位置并规划，暂停期间不移动。
- Step18 Objects/At/definition.kind/sceneId/Cells 已可复用；所有房间放置对象在主场景持有，必须过滤 sceneId==空字符串。成功放/拆发小型事件；Restore 合并为一次变化。GroundTile 路面/地毯无阻挡。不扩大建造区/不改 CanPlace。
- 资源采集会改 Collider 或隐藏对象；增加原资源实例的障碍变化事件（仅 Whole→Stump/Removed），共享导航按事件刷新受影响区域；读档静默 RestoreState 不发业务事件。
- 四人 collider 尺寸需在原生 Setup 审计确认；共享缓存使用四人最大占地包络，场景实例/原 art/所有 meta 和原日程不变。原 NpcGridPath 保留构造/API 供历史 Editor 路线工具，内部委托相同 A*，不保留并行 BFS。

## 准备修改的文件

新增唯一运行时文件 Scripts/NPC/GridPathfinder.cs（共享静态净空缓存、动态占用、四邻接曼哈顿 A*）。修改原 NpcGridPath.cs（兼容包装）、NpcScheduleMover.cs（最小 FSM/事件/路点）、NpcDialogueUI.cs（开关通知）、PlacementController.cs（成功事务通知）、GatherableResource.cs（碰撞阶段通知）、SaveSystem.cs（恢复导航钩子）。新增 Editor/Step19 测试与增量接线；主场景仅新增共享导航组件/根和四个 mover 引用，不重建任何旧对象。

## 保护/验证策略

Logs/Step19/Baseline.json 先记录 Assets/Packages/ProjectSettings 哈希；原 PNG/meta、三室内、其他场景、NPC 数据/Prefab/动画均保护。测试在 .s19 独立副本，Logs 隔离槽，不写正式 persistentDataPath；通过原生 Unity authoring 导出所需主场景/meta。先 A* API，再一人/四人实际运动，再对话天气、合法区域动态栅栏、F5/F9/Additive，最后原系统回归和非 Development Windows 实测。人工长时试玩/听感一律 NOT TESTED。
''',encoding='utf-8')
c=r/'.s19';assert not c.exists()
for f in ['Assets','Packages','ProjectSettings']:shutil.copytree(r/f,c/f)
for f in ['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md']:shutil.copy2(r/f,c/f)
print('BASELINE',len(baseline),'CLONE',c)
