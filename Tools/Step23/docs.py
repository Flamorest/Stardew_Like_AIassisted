from pathlib import Path
import shutil,re
r=Path.cwd();d=r/'Assets/Docs/Step23';o=r/'Logs/Step23'
def write(n,s):(d/n).write_text(s,encoding='utf-8')
write('MINE_GENERATION.md','''# 确定性房间与走廊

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
''')
write('README.md','''# Step23：五层随机矿洞与基础战斗

## 1. 目标与边界

四机器换Craftables外观；单个Additive矿洞场景承载五层随机房间/走廊、采矿、普通剑、三类敌人、HP与同次探险保存恢复。没有Boss/装备成长/无限层/迷雾/自动化/离线生产。Step22未实现，不假定存在。

## 2. 与前后步骤的联系

Step02 WorldItemSpawner与自动拾取；Step03/17唯一左键及工具动画接触（镐子仍IToolTarget）、原黄褐发Rival四向行走；Step05同一游戏时间；Step09原商店80G买剑/50G买镐与出售新矿；Step15同一个JSON v1；Step18合法建造区不扩大、洞内B禁入；Step19纯GridPathfinder.Search复用于主路和敌人；Step20业务/动物素材不改；Step21仅视觉替换四Prefab/Item图标，配方与事务代码不改。下游冶炼/成长仅预留铜铁水晶ID，不在本步开发。

## 3. 核心代码与流程

MineGenerator纯数据；MineLevel建立四主题Tilemap/演员并控制层进度；MineRock通过原IToolTarget受镐子命中；MineEnemy共用Idle/Chase/Warning/Dash/Cooldown/Windup；PlayerCombat合并剑命中/HP/无敌/闪烁（项目原来没有Health）。没有第二个Player、A*、物品、时钟或SaveManager。

一份InteriorRoom复用原转场/相机，在Bind时按game.mine重建；岩石与敌人的稳定id=cell.x+cell.y*保存宽度。原Prefab实例绑定不变，机器旧档自动显示新图。剑是toolKind=None普通物品，通过PlayerToolController专用ID分支复用Hoe四向姿态/接触时机，叠加剑，不触发农业Hoe事件；动作中每敌最多命中一次。

## 4. 配置与数值

Mine_Interior场景MineLevel：fixedSeed、mapWidth/mapHeight、五份MineDifficulty（主题、敌HP、伤害、岩石HP、移动速度）、四主题Tile与三组四帧动画。默认敌HP2→6、伤害5→13、速度1→1.6、岩石2/3击。PlayerCombat damage2、cooldown0.5、immunity0.6、HP100；实际攻击间隔还受原Hoe动作时长限制。敌感知7格、寻路间隔0.7秒与蓄力/冲刺时长在MineEnemy简洁状态分支中修改。

全部素材原图裁切，PPU16/Point/无压缩；怪物非整张盲切。四机器保留GUID、逻辑占格与配方，Craftables中织布木框外观标为候选；详见两个映射和对照。原61ID追加sword/copper_ore/iron_ore/crystal至65；铜15G、铁25G、水晶45G，旧矿/石ID不变。

## 5. 对后续功能的接口

MineGenerator.Walk/Fingerprint，MineLevel.World/Cell/Record/Next，MineRock.OnToolHit，MineEnemy.Hit，PlayerCombat.Hit/Hurt。扩展只消费原背包Item与商店/合成接口；不要直接删除演员而跳过Record，也不要在加载回调发奖励。仍是一台机器一批加工，不扩展采矿自动化。

## 6. 存档与跨 Step 修改

SaveData追加可缺省mine：active/seed/floor/hp/尺寸/最多五层变化列表（岩石和敌HP）。保存入口房间/玩家真实位置与尚未拾取物仍用原location/playerPosition/drops。恢复先原业务和日期→赋MineSave→原Additive加载MineLevel按种子重建/应用差异→原drops恢复→玩家解锁，不扣资源、不额外掉矿。旧档归一化inactive、100HP，避免死亡循环；预检拒绝未知格点实体、非法HP/尺寸/层数、墙内玩家、重复变化。

切层、主动离开、第五层完成或失败都会清除洞内尚未拾取的地面物；已入包的库存、金币、农场记录保留。离开结束本次探险，下次新种子；F9则还原保存时那次探险。活怪位置/当前FSM不保存，读档在原出生点恢复其剩余HP；已死亡者不复生。旧五室内、人物动画、动物/NPC业务与原PNG/meta保护。

## 7. 玩家操作与验证

打开原Assets/Scenes/Peninsula_Game.unity。矿洞在农舍东北的新木梁入口（最终坐标见DELIVERY），靠近面向E；鱼店Buy买普通剑80G和镐子50G。1–8选镐/剑，左键采矿/挥剑；E下楼，5F终点E完成；每层入口旁E返回。失败回农舍门前恢复HP，保留背包金币。洞内F5/F9或关闭重启后F9继续，同一玩家/相机。

真实检查、夹具边界、150地图报告、四机器回归与Windows跨进程证据见VALIDATION；测试独立Logs/Step23的槽，不覆盖正式LocalLow。四主题/采矿/剑/完成/加载图均实际画面，逻辑概览另标明数据图。

## 8. 限制与人工复核

机器四图来自Craftables，织布外观保留候选说明；灰色团状慢速怪源图未命名，按候选记录。敌人四帧循环+预警变色，没有完整专用攻击动画控制器/群体避让。剑复用原Hoe姿态叠加，仍需人工检查手部与四向动作自然度、音效与连续战斗平衡。边界墙纹理采用轻量邻接拼接，没有大型自动地形工具。没有将活怪坐标/FSM长期存档；切层地面物清除须及时拾取。人工长时连续游玩/听感未测试。
''')
write('DELIVERY.md','''# Step23 交付

运行Peninsula_Game原场景；Windows为Builds/Step23-Windows/Step23.exe。剑/镐在原鱼店Buy；快捷栏1–8选择，左键使用。农舍东北MINE入口E，E楼梯逐层到5F完成或入口E回农场，HP0回农舍门前。F5/F9沿原单槽。

新增Scripts/Mine五文件、Editor/Step23原生Setup/150地图检查、Art/Mine/Step23的48裁切图、Data/Mine/Step23四主题Tile、一个Mine_Interior场景、四Item。Prefab/Items的四加工机仅换视觉；新增入口与玩家剑显示/战斗组件。修改InteriorRoom/InteriorTransition、PlayerToolController、PlayerInteraction、SaveData/SaveSystem。原动画/五室内与NPC/动物脚本不改。

Inspector调参：Mine_Interior场景MineLevel的fixedSeed、mapWidth44–48/mapHeight28–32、floors与themes；原Player上的PlayerCombat调剑damage/cooldown/immunity。HP固定学习版100；怪感知/蓄力/冲刺参数在MineEnemy状态代码集中。更多尺寸需同步SaveRoom边界与校验，不提供中途更换生成版本迁移。

人工建议：

1. 从正常农场走到新入口，确认旧屋/田/道路仍好走。
2. 商店买剑/镐，四向普通挥剑、工具切换、UI屏蔽。
3. 四机器旧档加载与新放置，确认候选织布机辨识度。
4. 五层自由探索，近身/冲刺/蓄力三类敌人手感与墙碰撞。
5. 满包时掉落保留在地面，及时拾取后再切层。
6. 受伤、失败返回与HP恢复，不丢背包金币。
7. 洞内F5→退出→F9，重复加载检查已挖/已杀和掉落。
8. 小窗口阅读、声音和长时间难度仍待人工验收。
''')
write('VALIDATION.md','''# 真实验证与未测项

Unity6000.3.6f1，.s23独立Assets/Packages/ProjectSettings副本。正式LocalLow不用于测试；PlayFixture/WindowsFixture在Logs/Step23，原加工回归在.s23/Logs/Step21/PlayFixture（结束前复制证据）。

Generation.txt：30固定Seed×5层=150组，包含完整地图/房间/实体指纹一致、入口/出口连通、岩石不堵主路、安全区与房间数量检查。Seed0五层逻辑概览另有PNG，四主题以实际GameView为准。未用单张地图冒充随机质量。

Play-write.txt及Windows-write/read.txt：正常场景注册、原店交易购剑/镐，真实E入洞、原镐动画接触破岩、原掉落自动入包、真实E推进五层、三类型FSM/剑动画击杀、无敌间隔、F5/F9、未拾取掉落数量、主动返回后同档恢复。Windows新进程恢复5F/HP75与破坏/击杀差异、重复F9无重复演员、第五层完成、死亡回农舍保留库存金币，并能重新进洞返回。

测试明确供应/夹具：暂停时钟、玩家站位、固定seed12345与隔离敌人目标/攻击样本间补HP；商店Buy调用原事务API。工具/剑左键、楼梯/入口E、F5/F9均真实Input System。不是人工连续试玩。ProcessingRegression复用原101项加工输入流程，只适配物品注册总数65，覆盖四机器新Sprite制作/放置/加工/取货/保存加载。Placement/Fishing/NpcRegression分别原箱台建造、钓鱼实际输入与真实半岛A* API；具体结果以完成标记和报告为准。

失败保留：首轮随机深层可能缺某敌类型，补深层保底后复跑150地图与战斗；首轮加工夹具只改Length65漏改Distinct61，改为65后重跑，未改原加工业务；源图候选以声明为准。入口初版被旧农舍屋顶影响辨识，最终仅移动新增入口和放大标识，旧屋不挪动。

后台Editor SearchInit ArgumentOutOfRange、Windows退出ComputeBuffer析构警告与业务异常分别记录；不宣称Console零警告，不修改License/Hub/.NET。最终编译/构建/导出保护看Build.txt/Final.log/Audit.json。

人工长期连续游玩、声音、四向姿态自然度与难度平衡NOT TESTED；已实现功能不以人工体验通过措辞替代。截图为实际Play/Windows（Theme1–5、PickaxeSwing、Sword方向、Combat、Restored、Loaded、FifthComplete、DeathReturn、Entrance），四机器对照和数据概览另标性质。
''')
for p in o.glob('*.png'):shutil.copy2(p,d/p.name)
for n in ['Generation.txt','Play-write.txt','Windows-write.txt','Windows-read.txt','ProcessingRegression.txt','PlacementRegression.md','FishingRegression.md','NpcRegression.md']:
 p=o/n
 if p.exists():shutil.copy2(p,d/n)
write('STATUS.md','# Step23 状态\n\n实现：四机器Craftables换图（含候选织布机）、五层随机地图、采矿、普通剑、三类FSM、HP、返回与原v1存档。\n验证：150地图通过；矿洞Play与Windows跨进程通过；原加工回归通过。其他回归见各原报告/最终审计。\n未测：真人长时手感/听感；机器候选、挥剑姿态需人工确认。\n后续：矿石冶炼/装备成长未实现，Step22仍未完成。\n')
print('docs written')
