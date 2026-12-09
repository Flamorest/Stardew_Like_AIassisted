# Step23：五层随机矿洞与基础战斗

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
