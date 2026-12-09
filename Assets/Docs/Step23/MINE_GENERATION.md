# 确定性房间与走廊

默认48×32；MineLevel Inspector mapWidth支持44–48，mapHeight支持28–32。新探险保存尺寸，旧探险继续使用保存尺寸；SaveRoom最大边界48×32不扩大。修改Generator代码和范围时必须同步存档校验/房间边界，当前无生成版本迁移。

System.Random(unchecked(runSeed*397+floorIndex*7919))驱动全部布局与初始实体；入口新探险seed来自Environment.TickCount（只产生一次种子），fixedSeed非0可重复重放，不使用UnityEngine.Random。生成指纹包含完整地形、入口/出口、房间与实体分布。

240次以内尝试5–8个5–9×5–7矩形房间，一格缓冲。不足5间则用六个固定房间兜底；按生成顺序随机水平/垂直先连接L形走廊，横向额外一格。BFS取距离入口最远的房间中心放楼梯；复用GridPathfinder.Search留出入口到出口主路。资源/怪只放室内非主路、离入口≥4、离楼梯≥3的位置，实体互距≥2。深层保底三类型，避免纯随机漏刷。

岩石阻挡基于同一floor逻辑与小列表；敌人每0.7秒最多一次原A*，每次移动用脚底四角检测地板与存活岩石。TilemapCollider墙与floor互补，碰撞类型Grid，无零碎墙Collider；地板无碰撞，墙边/角按下方/侧方邻接选择同主题纹理。

实体概率：每候选格总概率(10+2×层)%；怪概率(层+1)%，深层三类型保底；资源种类随层开放，1F石/旧矿/铜，3F起石/旧矿/铜/铁/水晶等概率，深层稀有比例更高。每类单次固定掉落1，死亡先记录hp0再生成，不另开随机奖励序列。

```mermaid
flowchart LR
 A[runSeed+floor] --> B[矩形房间+L走廊]
 B --> C[bool二维地形与BFS距离]
 C --> D[安全入口/最远楼梯/实体点]
 D --> E[四主题Tilemap+演员]
 E --> F[HP变化差异记录]
 F --> E
```

[五层逻辑概览](GENERATION_OVERVIEW.png)来自Unity实际Seed0输出，绿=入口、黄=出口、棕=可走地面；不是GameView。Generation.txt包含30 Seed×5层150组连通/复现/安全距离检查；实际四主题另见Windows截图。
