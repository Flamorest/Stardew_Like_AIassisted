# Step11：NPC 日程、移动与网格寻路

## 1. 目标与边界

原海滩四人按06:00–12:00、12:00–18:00、18:00–次日02:00三个时段前往不同目标。四方向真实行走帧、到点Idle、当前对话者Talking停止、关窗续走、睡觉/自动跨日复位均在同一Game场景完成。

只处理静态障碍BFS与当前路径扫掠，不做行为树、群体避让、动态最优寻路、进屋/切场景、天气日程、任务或存档。NPC不会Destroy/Instantiate重建身份，Step12室内功能尚未开始。

## 2. 与前面步骤的联系

| 来源 | 实际复用与保护 |
|---|---|
| Step00 | 同一96×80半岛Grid、Ground/显式Board地板、真实Collider、四个原NPC根对象、原SpriteRenderer/Capsule/FootSorting；源Lewis/Marnie/Jas像素 |
| Step01–02 | 原背包、快捷栏、物品/掉落与拾取不改；触发器不视为路线阻挡 |
| Step03 | 唯一PlayerInteraction E→IInteractable链、同根NpcInteractable，未新增E监听或动画子物体 |
| Step04 | 实际树干/树桩/石矿碰撞；下一次寻路自然读取采集后的Collider，不改HP/掉落 |
| Step05 | 同一GameTime.HourChanged/DayChanged，读取已完成更新的Hour/日期，不改事件顺序 |
| Step06 | 农田、种植/收获及每日成长规则不改，NPC目标不占农田/农场入口 |
| Step07–09 | 两箱、工作台、鱼店和业务UI不改，日程不按任何业务窗口全局暂停 |
| Step10 | 原Profile、头像、Friendship/GiftedToday、共享NpcDialogueUI.Current/IsOpen；无Profile告示牌仍计时提示 |

新增运行时脚本仅两个，**没有修改旧运行时脚本、源Prefab、ProjectSettings或历史资料/头像**。只在四个原NPC根对象增加Rigidbody2D和NpcScheduleMover，不移动Edit状态的原始坐标，不Apply历史Prefab。

## 3. 模块与核心技术

```text
GameTime.HourChanged → 计算3时段 → 仅时段变化才规划
GameTime.DayChanged → 安全Close当前对话 → 复位homeCell → 晨间规划
           ↓
NpcGridPath：Grid格中心 + Ground/Board + 脚底尺寸实体检查 → 4邻接BFS
           ↓ 缓存节点
NpcScheduleMover.FixedUpdate：Collider.Cast → Kinematic MovePosition
           ↓ 方向/Idle/Walking/Talking
原SpriteRenderer按帧数组更新 → 原FootSorting.LateUpdate按脚底Y排序
           ↑ 原NpcDialogueUI.Current==本NPC：仅本NPC暂停/面向玩家
```

PeriodAt明确把Hour>=18或Hour<6归晚间；00:00–01:50仍同一游戏日。DayChanged不依赖HourChanged，所以06:00睡到次日06:00也会复位；随后可能到来的HourChanged发现仍是晨间，不重复规划。禁用再启用移动组件只按当前时段重算，不触碰关系组件或每日礼物状态。

BFS限定RectInt(0,0,96,80)，队列/访问集合/前驱字典，4邻接回溯。格中心由原Grid换算。CanStand在Capsule外接框基础上加.04单位余量，四角检查Ground或**明确的Board Tile**，再以原Collider空间查询排除实心物。不是“没碰撞就能走海面”；Surf等装饰不作为地板。触发器、玩家和有Profile的NPC不参与静态规划，告示牌仍是实体。一次新路线才做BFS，不每帧遍历地图。

原NPC Capsule保持非Trigger，新增Kinematic Rigidbody2D、无重力/冻结旋转/Interpolate。Kinematic之间不做互相阻挡，Default层矩阵保留。每次物理移动先Capsule.Cast：忽略其他NPC，遇玩家停止并保留原路线，玩家离开后续走；不靠物理推玩家。新静态障碍只尝试一次改路，失败保持Idle并给一条含人物/目标的Warning，不刷屏/穿墙/自动反复重试。复杂动态避障不在本步。

初始原整数坐标沿轴对齐到格中心，然后走缓存节点；不做斜角穿越。对话期间只更新新时段目标，不移动；关窗后使用最新缓存路线。跨日先关绑定对话再回homeCell，保留同一个NpcInteractable及关系。

## 4. 代码、素材与 Inspector

| 路径/字段 | 用途 |
|---|---|
| Assets/Scripts/NPC/NpcScheduleMover.cs | 每人一个；clock/npc/dialogueUI/grid/ground/details/boardTile/obstacleMask、homeCell/schedule[3]、moveSpeed=2.5、framesPerSecond=7 |
| Assets/Scripts/NPC/NpcGridPath.cs | 普通C# BFS/脚底可站立检查，无MonoBehaviour/全局管理器 |
| Assets/Art/NPC/Step11/{NPC}/ | 每人4方向×4张16×32 PNG，PPU16/Pivot(8,0)/Point/无压缩/无MipMap |
| Assets/Editor/Step11/ | 增量Setup、只读场景Inspect、Editor/API与真实Play检查、animation_map.json |
| Tools/Step11/prepare_art.py | 原图可靠格裁切、源哈希/alpha脚底/实际帧预览与映射生成 |
| NPC_ANIMATION_MAP.md / NPC_WALK_PREVIEW.png | 16个方向组的原图矩形和3–4个不同相位；没有静态替代/镜像方向 |

三时段坐标为**格坐标**，目标脚底世界XY由Grid中心得到(+.5,+.5)，不是建筑内部位置：

| NPC / 原始Edit脚底 | homeCell（跨日） | 早晨目标 / 朝向 | 下午目标 / 朝向 | 晚间目标 / 朝向 |
|---|---|---|---|---|
| Grandpa (57,24) | (56,24) | (75,16)码头入口/Down | (66,21)海岸/Left | (56,25)住宅西侧/Up |
| Grandma (69,22) | (60,24) | (71,22)鱼店外安全点/Left | (62,22)休息点/Down | (60,25)住宅东侧/Up |
| Granddaughter A (63,20) | (54,24) | (65,18)沙地/Right | (51,36)中部道路林缘/Up | (54,25)住宅西侧/Up |
| Granddaughter B (79,17) | (62,24) | (61,21)住宅外/Left | (77,18)码头入口东侧/Down | (62,25)住宅东侧/Up |

坐标由原生只读场景扫描核对（Logs/Step11-SceneScan.txt），12段路线均可达；最长A沙地到林缘32格约12.8秒，小于默认时段36现实秒。路径只承诺当前实际地形/障碍配置，手工移动建筑或增大Collider后重新验证。

Inspector改速度/FPS、homeCell与schedule三项目标/终点朝向即可；方向沿用Down0/Right1/Up2/Left3。直接Sprite数组驱动原Renderer，没有Animator/Clip第二套系统。Step10肖像不替换世界帧；两孙女仍为Jas两装扮的项目人物设定。脚底锚点/真实有效帧数见[NPC_ANIMATION_MAP](NPC_ANIMATION_MAP.md)。

Tools > Farm Lab > Setup Step 11只补缺失组件/引用/帧配置；重跑保留已有速度、FPS、home/目标、Body与原Collider/Renderer设置。原PNG/meta/GUID、原四人的Profile/头像和历史场景不改。

## 5. 交给后一步的接口

NpcScheduleMover公开只读 State、Facing、CurrentPeriod、TargetCell、RemainingSteps、RoutePlans（便于观察路线是否被重复规划）；PeriodAt(hour)、RefreshSchedule()供明确的时段刷新。NpcGridPath.CanStand/CanWalk/FindPath是小工具，仍依赖本场景真实Tilemap/Collider。没有移动状态存档或通用AI服务。

Step12可把homeCell延伸为室内入口/传送规则，但要保留同一个NPC Profile/关系，不复制另一份人物状态。Step13按profile.id查询目的地、State与Friendship，不重做对话/移动。Step14可调整日程配置或目标，需在适当事件触发新路线，本步没有天气监听。

Step15保存稳定profile.id、位置、Facing、当前时段/必要移动状态及Step10关系/赠礼日期；静态目标/帧数组不保存为运行副本。加载与地图/关系恢复顺序需另行设计，本步不写存档。

## 6. 跨 Step 依赖与修改影响

Grid原点/格长、地板Tile类型、实体碰撞层或NPC尺寸变化都会改变寻路。obstacleMask默认Default=1，Editor检查覆盖全部现存非Trigger Collider；不能漏掉DeepWaterCollision/建筑/资源。码头仅接受原Board引用，不能把任意GroundDetails当陆地。以后切季节地板/多场景需重新验证可走来源。

HourChanged只换时段，DayChanged必须独立订阅；改Step05事件顺序会影响NPC、作物和送礼。NpcDialogueUI.Current/IsOpen决定仅哪一人停止；不要改成“任何UI打开就停全部NPC”。原E仍查询NPC根Collider，新增子Renderer/Collider时要保留接口命中对象。

FootSorting继续在LateUpdate使用当前Transform脚底Y；不要由行走帧Alpha或头像改变Pivot。关系与GiftedToday由Step10维护，移动与时段切换不能重置它们。身体碰撞保留玩家阻挡；暂不做NPC互相避让，经过时允许短暂交叠，终点配置已错开。

## 7. 3–5分钟人工复查与实际状态

打开Peninsula_Game→Play，四人从原站位出发。沿路到海滩，早晨可在上述目标附近找到他们；默认36现实秒到12:00、再36秒到18:00。A下午会沿路走到(51.5,36.5)林缘，晚上四人回住宅周围。站到移动者面前按原E：此人停下并面向玩家，其他人继续。Esc/I/Tab或Close退出后续走。

Editor中F6选择stone给Grandpa，或parsnip给Grandma；对话里点话题、Give Gift，确认准确扣1与每日限次。开窗跨12:00/18:00后关窗，应前往新目标。到农舍门(26,63.6)朝上E睡觉，看回家点/新晨间路线；累计关系保留、每日资格恢复。默认约120现实秒后02:00也会走同一个新日处理，午夜不会先换日。鱼店(73.5,23.9)、两箱、工作台照旧E，业务UI不应让所有NPC停住。

菜单：Tools > Farm Lab > Validate Step 11、Run Step 11 complete acceptance；运行自动验收时不要手动输入。Editor/BFS检查、真实Input System/物理/Renderer分别记录在VALIDATION、PLAYMODE_VALIDATION，确切执行与修复说明见DELIVERY。时间边界由Editor准备前一tick后正常推进；观察期间暂停GameTime仅是夹具，NPC物理更新继续。截图采用原491×262 Game View，无广角相机替换。

Unity6000.3.6f1 最终 **36项Editor/API、48项Play检查通过**，含重进Play。首次联合朝向断言与后续合成输入/站位同步夹具失败已保留并定向复测，详见[DELIVERY](DELIVERY.md)。已查看[真实帧预览](NPC_WALK_PREVIEW.png)、[早晨](NPC_Morning_Play.png)、[下午四张Game拼排](NPC_Afternoon_Play.png)、[晚间](NPC_Evening_Play.png)、[移动中对话与送礼](NPC_Talking_Play.png)。下午拼排是4张原相机截图，不是单一广角画面。

## 8. 已知限制与后续建议

寻路是静态4邻接，未做群体避让、动态最优改路或任意尺寸地图。当前路线新实体阻挡只改路一次；若持续挡住，则等待下个时段/明确刷新。玩家挡路会使该NPC等待；其他NPC不阻挡路线，所以可短暂重叠。不同场景/地板或大幅改Collider后需复验。

64张原图派生帧均按32像素格底锚点，原画自身格内姿态/发饰变化保留，未用Transform抖动伪造动画。孙女身份设定、Step03原画朝向差异、Step06/08物品占位沿用历史记录。无NPC进屋、天气、任务、存档或钓鱼动作。

NOT TESTED：Windows独立构建、多分辨率人工观感、用户长时间连续手玩。自动化采样与截图查看不等于用户人工确认全部观感；Unity后台Search/TLS/授权日志与实际业务结果分开记录，不声称Console零异常。
