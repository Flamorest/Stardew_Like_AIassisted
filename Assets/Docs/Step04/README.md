# Step 04：资源采集、树桩阶段与掉落

## 1. 本 Step 目标与边界

继续开发唯一的 `Assets/Scenes/Peninsula_Game.unity`。现有农场和森林中的树木、树桩、石头、矿石、杂草均可用工具采集，命中先减次数，达到阈值后结算本阶段掉落。树木在同一个对象上变成树桩，再砍两次才消失。

本步只有一个新增核心运行时脚本 `GatherableResource.cs`。不实现资源成长/再生、倒树演出、农业、时间、工具等级/耐久、交易或存档。原图、新少女动画、NPC、UI 与地图保持现状。

## 2. 与前一步的联系

| 来源 | 实际复用 |
|---|---|
| Step00 | Game 场景内 Oak/Pine/两种 Stump/Stone/Ore/Weed 的既有 Prefab 实例、SpriteRenderer、脚底 Pivot、FootSorting、树干/石块 Collider；树桩 Sprite/碰撞尺寸取自原 Step00 树桩 Prefab |
| Step01 | 原 `wood/stone/ore/fiber.asset`、ItemDefinition、PlayerInventory、24 格背包、快捷栏与 OnChanged；没有新增物品定义 |
| Step02 | 同一个 `WorldItemSpawner`、WorldItem Prefab、自动拾取、剩余容量/满包处理、G/Shift+G 和离开再返回拾取锁 |
| Step03 | ToolKind、IToolTarget.Accepts/OnToolHit、Animator 0.16 秒命中事件、0.32 秒动作结束、移动锁与 UI 防穿透、NPC 对话、GridToolHit |

四处 Step03 `ToolTargetProbe` 只在已确认资源实例上移除，替换为 GatherableResource，不同时响应两个 IToolTarget。小改 `Step03Setup.AddProbe`：目标已有任意 IToolTarget 时跳过，防止之后重跑旧 Setup 把探针重新挂回。旧 Step03 探针验收是历史步骤记录，当前采集验收使用 Step04 菜单。

没有修改 PlayerToolController、PlayerInventory、WorldItemSpawner、WorldItem 或旧物品资产，也没有 Apply 到历史 Step00 Prefab。

## 3. 本步模块与核心技术

```text
快捷栏工具 → Step03 动画命中帧 → IToolTarget.OnToolHit
                                      ↓ 正确工具，剩余命中次数 -1
                       未归零：闪色 / 归零：关闭本次结算入口
                                      ↓
                    树身 → 原对象换树桩 Sprite/Collider/HP
                    树桩、石、矿、草 → 关闭 Collider/Visual → Destroy
                                      ↓
                Spawner.Spawn(原 ItemDefinition, 数量, 可达落点)
                                      ↓
                 原 WorldItem 自动拾取 → AddItem → 背包 / 地面剩余
```

`GatherableResource.OnToolHit` 只处理收到的一次命中，不读取鼠标、不另做目标查询。错误工具和已失效资源立即返回。每次有效命中减少 1，并短暂闪色；达到 0 时先关闭 available，最终破坏时同步禁用 Collider 和 SpriteRenderer，再发掉落、销毁，从而挡住 Destroy 延迟期间的重复结算。

树身结算后在同一 GameObject 上设置 Stump 阶段，替换已有树桩 Sprite、较小的 BoxCollider2D 和独立 stumpHits/stumpDrops，再开放下一次命中；Transform、脚底排序组件不变。运行时剩余次数和阶段不序列化，重新 Play 恢复初始资源。

同文件 `DropEntry` 仅保存 item、minCount、maxCount、probability。每项独立判断，数量用包含两端的 Random.Range(min,max+1)。0 概率始终跳过，1 概率始终掉落；普通 70% 草掉落仍按随机处理。配置错误由 ConfigurationError 与 Editor 验证明确报出，Awake 也检查一次必填引用，没有运行时全局查找或 Manager。

Setup 在每个资源脚底附近选一个空地 dropOffset，优先下方 .75 单位，用一次性物理检查保留 .4 单位余量，覆盖 Spawner 的小幅散堆偏移。采集 Spawn 不传 droppedBy，因此没有主动丢弃者锁。运行时只使用这个可编辑落点，不重复实现合并、拾取或全场扫描。

## 4. 关键资源与 Inspector

全部挂在真实农场与森林环境实例上，共 **58 个**：

| 资源 | 实例数 | 工具 / 命中次数 | 阶段结算掉落 |
|---|---:|---|---|
| Oak | 19 | Axe，树身 4 → 树桩 2 | 木头 4–6 → 木头 1–3，均 100% |
| Pine | 17 | Axe，树身 5 → 树桩 2 | 木头 5–7 → 木头 1–2，均 100% |
| 原有 OakStump | 1 | Axe，2 | 木头 1–3，100% |
| 原有 PineStump | 1 | Axe，2 | 木头 1–2，100% |
| Stone | 12 | Pickaxe，2 | 石头 2–3，100% |
| Ore | 1 | Pickaxe，3 | 矿石 1–2 + 石头 1–2，各 100% |
| Weed | 7 | Axe，1 | 纤维 1–2，70% |

Bush、BeachRock、栅栏、箱子、建筑和路牌继续作为环境/原交互物，不采集。杂草原来没有 Collider，只在 Game 实例上补 .65×.4、offset=(0,.2) 的 BoxCollider2D Trigger，不阻挡行走。树干保持原 .75×.55，变树桩后为 .65×.5、offset=(0,.15)，完全砍掉后立即禁用。

| 文件 | 用途 |
|---|---|
| `Assets/Scripts/Gathering/GatherableResource.cs` | 唯一新增运行时脚本，包含 DropEntry、ResourceStage 与资源组件 |
| `Assets/Editor/Step04/Step04Setup.cs` | `Tools > Farm Lab > Setup Step 04`，只补缺失组件/Spawner 引用，按真实 Prefab 来源识别资源 |
| `Assets/Editor/Step04/Step04Validation.cs` | `Validate Step 04`，配置、可达落点、单接口、重复 Setup、参数/位置保留 |
| `Assets/Editor/Step04/Step04PlayCheck.cs` | `Run Step 04 complete acceptance`，真实输入/动画/物理/uGUI/重启 Play |
| `Assets/Scenes/Peninsula_Game.unity` | 本步唯一修改的场景；没有新建资源测试区或专用 Prefab |

Inspector 的 acceptedTool、maxHits、drops、dropOffset、flashSeconds、hitColor 均可调整。树木另有 stumpSprite、stumpHits、stumpDrops、stumpColliderSize/Offset。树身 drops 与树桩 stumpDrops 分开配置。Play 内 Stage/RemainingHits 可由调试器/API 观察。原有独立树桩的 Whole 表示“初始完整资源”，它本身没有第二阶段。

重新 Setup 不重置已有资源的 HP 配置、掉落、位置或有效引用。若手工移动资源靠近水边/障碍，须同步检查 dropOffset 并运行 Validate；本步不自动覆盖手工选择的落点。详细对象坐标导出在 `Logs/Step04-Resources.csv`。

## 5. 给下一步的接口

Step05 可以在未来“新的一天”事件中驱动资源刷新。本步没有时间订阅、刷新列表、重生计时或保存初始资源的管理器；未来需明确刷新规则、初始 Prefab/坐标和跨日状态，再添加一个简单的日刷新接入点，不能依靠反复执行 Editor Setup 充当游戏重生。

Step06 继续订阅原 `PlayerToolController.GridToolHit(ToolKind, Vector3Int)`，用 Hoe/WateringCan 和农田范围实现农业。采集组件只接受 Axe/Pickaxe，原工具控制器的 Hoe/Can 分支直接走格子回调，因此农业和本步资源 HP 不冲突。

后续新资源可直接配置同一个 GatherableResource，明确赋值现有 Spawner；掉落项继续引用已有 ItemDefinition。要添加资源类型，先配置字段，不需要 Oak/Pine/Stone 继承类。

## 6. 跨 Step 依赖与修改影响

改 ToolKind/IToolTarget 要同步工具输入和资源接受类型；改动画命中事件会影响每挥一次的结算时刻。不要在资源里再读输入或安排另一份计时。改树/树桩 Sprite、Pivot、PPU、Transform 会影响脚底、遮挡、碰撞和落点；不能用移动对象来补错 Pivot。

改 Spawner.Spawn、WorldItem 拾取锁或 AddItem 返回“剩余数”的语义，会影响采集掉落守恒及主动丢弃。ItemDefinition.icon 同时影响背包/快捷栏/世界显示；保持 ID、GUID 和旧 Sprite fileID 稳定。

Step00 历史 PNG、Prefab、动画和 `Peninsula_01.unity` 不覆盖。后续增量开发继续只改 Game 场景，不能重跑 Step00 Builder 重建布局。当前 Step03 Setup 会保留真正的 IToolTarget；Step04 Setup 不调用前面步骤的构建工具。

## 7. 测试与完成状态

最短人工复查：打开 Game → Play → F7→F8 → 1 选 Axe。到 (20,64) Oak 南侧朝上左键 4 次看树桩与木头，再 2 次清桩；2 选 Pickaxe，敲 (24,57) 石头 2 次、(22,58) 矿石 3 次；用错工具不生效。森林杂草 Axe 1 次，有 70% 概率获得纤维。所得材料仍可 G/Shift+G 丢弃、走开再回来拾取；最后去海滩按 E 对话。

真实 Unity 编译/接线结果在 [VALIDATION.md](VALIDATION.md)，Input System、Animator 事件、Rigidbody2D、触发拾取和 uGUI 的真实 Play 记录在 [PLAYMODE_VALIDATION.md](PLAYMODE_VALIDATION.md)。完整验收菜单会进入两次 Play，并临时改测试实例的概率/数量和背包以覆盖边界；不应同时手动操作。概率 0/1 测试值仅存在于 Play，不写回默认 70%。

最终实际通过 **17 项原生检查、61 项 Play 检查**。主窗口执行过初次接线，最终完整验证在同一工程的短路径验证副本完成，随后校验源代码/场景并回写。批处理的 Unity 内置 Search 索引初始化有越界异常记录，未中断玩法测试；详情在 VALIDATION，不能据此声称整个 Editor Console 零异常。

实际截图：[树身](Tree_Before_Play.png)、[退开后可见的树桩](Tree_Stump_Play.png)、[清除后](Tree_Cleared_Play.png)。若主编辑器一直打开旧场景，请重新打开 Game 场景使它加载已回写的接线。

自动化不等于用户人工验收连续动画或所有画面。树身/树桩/清空的实际截图用于检查阶段外观；遮挡、相机观感与不同窗口比例仍建议手动查看。没有执行 Windows 独立播放器构建。

## 8. 遗留问题

没有资源再生、存档、工具升级/耐久、倒树演出、粒子、掉落数量浮字。清理结果只持续当前 Play，会话重启恢复初始资源。源矿石仍为项目原通用橙色图标，不表示具体矿种。

Step03 原图问题保留：Pickaxe 朝左第三帧朝向右；Axe 背向第三帧侧挥；WateringCan 背向第三帧水花偏左。它们不改变玩家逻辑朝向和前方命中位置，本步不修改原图或动画。

当前落点针对已有静态地图验证。以后新增建筑/动态阻挡或移动资源时，应重新配置并验证落点；若需要运行时落点避障，再按具体玩法扩展，不能假定本步静态 offset 能处理未来所有地形变动。
