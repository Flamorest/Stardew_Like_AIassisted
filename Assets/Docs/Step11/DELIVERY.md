# Step11 实际交付

2026-10-24（用户时区Asia/Shanghai），Unity6000.3.6f1 / Windows。原工程短路径隔离副本内原生编译、只读地图扫描、增量接线、Editor/API与真实Play验证，逐块/哈希审计后回写。没有运行旧Builder或调整Hub/License/.NET/证书。

## 文件与场景变化

- 仅新增2个运行时脚本：NpcScheduleMover（日程、状态、缓存路线、物理移动、Sprite动画）、NpcGridPath（陆地/实体足迹判断、有限4邻接BFS）。**旧运行时代码零修改**，旧Profile/关系/头像/时间/交互/UI都保留。
- 四个原NPC根对象各增加一个Kinematic Rigidbody2D和一个NpcScheduleMover，保持原非Trigger Capsule与SpriteRenderer/FootSorting；没有新NPC、动画子对象、Animator、全局管理器或输入监听。
- 原图顶部已确认的16×32格，分别Lewis/Marnie/Jas x0/Jas x192，两装扮绝不混用。64张派生PNG/16方向组、每组4序列帧（3–4不同相位），16PPU、脚底Pivot(8,0)、7FPS。无镜像/静态替代方向，不改变Step10肖像。精确矩形、源哈希与实际预览见NPC_ANIMATION_MAP和animation_map.json。
- Editor3文件：Step11Setup（含只读Inspect）、Validation、PlayCheck；Tools/Step11提供可复现裁切和审计回写脚本。README八节、根导航只追加。
- Game场景1028→1036个序列化块：8个新增组件块，全部1028旧块保留。只有4个原NPC的Prefab实例块追加组件记录；旧Transform/Sprite/Collider/排序/Profile/所有旧对象字段逐字一致，原Prefab源资产未Apply。
- 191张旧PNG、511份旧meta以及其他历史资产/文档/项目设置按SHA256保留；四个旧NPC的Edit坐标仍为(57,24)/(69,22)/(63,20)/(79,17)。

## 日程、物理与接口

三段06–12/12–18/18–02，午夜仍晚间。只在目标时段变化、DayChanged或一次新静态阻挡时规划；日切先Close当前对话，再回homeCell、开始晨间路线，不依赖06→06是否有HourChanged。移动不改关系/送礼标记，Step10在同一个DayChanged里处理每日资格。

日程具体格坐标和朝向见README表。原生扫描12段均可达，最长A的(65,18)→(51,36)32格约12.8秒，小于默认时段36秒。Ground+明确Board Tile提供地板来源；非Trigger实体足迹查询拒绝水边、屋基、树石、围栏，海面即使临时无Collider仍不能成为路径。

Kinematic MovePosition前使用原Capsule.Cast，玩家挡住时等待、离开后续走；NPC之间无复杂避让，允许短暂交叠，四人终点已错开。实际没有调整Layer矩阵，Default obstacleMask覆盖所有现存实体层。只当前对话者Talking停止并面向实际玩家，其他NPC不受商店等无关UI影响。

可读接口：State/Facing/CurrentPeriod/TargetCell/RemainingSteps/RoutePlans；PeriodAt与RefreshSchedule；路径工具CanStand/CanWalk/FindPath。Inspector配置速度/FPS、homeCell、schedule[3]和显式世界引用。Setup重跑保留手动目标/速度/FPS/Body设置及原Renderer/Collider，原关系组件与稳定profile.id保持。

## 实际结果与测试夹具修复

最终 **36项Editor/API、48项Play检查通过**。报告区分原生地图/路径数据与实际Input System/Collider/Renderer。完整三时段、午夜/自动日切、真实农舍E睡觉、关系/送礼、入口/旧系统回归已执行，第二个Play验证原始位置/身份、0关系、晨间计划和原世界复原。

首次主Play：42项通过，1条“话题+固定Down朝向”的联合断言失败。后续改为按实际玩家相对位置判朝向；两次短复测暴露合成按键阶段过短以及Rigidbody准备站位后Transform尚未同步，E未打开导致后续4条关联断言失败。测试夹具改用正常键盘阶段、最新NPC位置，并在设置Rigidbody后等待一帧，再走原E链。最终同一份业务代码的短复测全部通过（actual=0/expected=0，Talking、正确话题/头像、准确送礼、关闭续走）。不是通过放宽移动/碰撞规则消除失败，也没有改NpcDialogueUI/PlayerInteraction。

原始失败报告与日志保留：Step11-FirstPlayReport.md、FirstFollowupReport.md、SecondFollowupReport.md以及对应日志。最终PLAYMODE_VALIDATION汇总有效主流程和通过的定向复测；完整入口以后也使用修正后的夹具。业务代码在这些Play轮次间未改动。

实际移动监测：四人早/午/晚/次日晨间/睡后晨间均到点Idle；随物理时间变化采样自然轨迹的地板/实体，16个人物方向组合均观察到多张实际Renderer Sprite，脚底排序随Transform更新。采样不保证卡顿帧内每个中间物理tick都被单独观察；正式移动则每次FixedUpdate均执行Cast。12:00/18:00开窗期间只缓存新目标不漂移；关窗去新目标。00:00无新计划或礼物解锁；02:00和真实睡觉都晨间重置一次，不重复BFS。单人停、其他3人继续，商店UI不全局停人。

失败边界为明确运行夹具：目标改成鱼店实体格，NPC原地Idle且只Warning一次；短直线用玩家阻挡，实际不推玩家、不重规划，玩家移开后同一路线到点，结束恢复配置。故意无路Warning是预期证据，不能计为意外业务异常。

精简回归实际输入：移动中原E、话题、GiveGift（stone -1/Grandpa+10、每日限次、次日再送累计20）；鱼店E/Buy（300→280）、两箱E、工作台真实制作、告示牌旧E/4秒关闭、斧头砍树/镐子采矿与掉落拾取、Hoe/种子/水壶、一次共享日切长作物并保留关系。没有复制重跑前十步全部验收。

## 截图与日志

已查看原帧预览和7张实际491×262 Game截图：Morning、Evening、Talking，Afternoon_Grandpa/Grandma/GranddaughterA/GranddaughterB。NPC_Afternoon_Play是上述4张不缩放拼排并加标签，非单一广角相机。边界时间用Editor设前一tick再正常AdvanceTime，暂停时钟仅用于观察，NPC物理更新继续；NPC移动没有用API瞬移代替。精确玩家站位由Editor夹具准备，日切home复位是正式游戏代码。

- Logs/Step11-Import.log：首次原生编译。
- Logs/Step11-Scan.log与SceneScan.txt：未改场景的陆地/碰撞/12路线扫描。
- Logs/Step11-Data.log、FinalData.log、DocsImport.log：Editor/API、最终障碍层覆盖复核与源码/资料原生导入。
- Logs/Step11-Play.log：完整主流程，failures=1为上述联合断言。
- Logs/Step11-FirstFollowup.log、SecondFollowup.log：夹具问题的原始失败证据。
- Logs/Step11-Followup.log：最终对话/重进Play定向复测，STEP11_PLAY_CHECK_COMPLETE failures=0。
- Logs/Step11-Baseline.json、GameBefore.unity、SceneDiff.txt、Preflight.json、Export.json、FinalAudit.json：历史哈希/原场景/逐块增量/回写核对。

已读Import/Scan/Data日志各有1次授权后台“Access token is unavailable”更新提示，仍正常完成原生编译/退出。主Play、两次失败短复测与最终短复测各1次Unity Search.SearchDatabase/IndexationOnStartup越界；这些日志均无C#编译错误/TLS Curl35。主Play有1条故意无路Warning。未改引擎索引、证书或授权配置，不声称Console零异常。

## 遗留与手测

NOT TESTED：Windows独立构建、多分辨率人工观感、长时间连续人工体验；不做动态最优寻路/群体避让，NPC相遇可短暂重叠，新静态阻挡只改路一次。源画像素相位/衣饰变化保留，Step03原画方向差异和Step06/08占位仍按历史记录。无进屋、天气、任务或存档。

Game→Play，去海滩观察三个时段（默认36现实秒一段）；移动NPC面前E，只有此人停，话题/赠礼正常，Esc后续走。开窗跨12/18点再关看新目标；农舍E睡觉确认次日晨间路线与每日送礼重置。最后查两箱/工作台/鱼店入口。完整坐标和3–5分钟操作见README。
