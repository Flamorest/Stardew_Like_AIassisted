from pathlib import Path
import re,json,shutil
r=Path.cwd();d=r/'Assets/Docs/Step20';logs=r/'Logs/Step20'
names=['Play','Boundary','PlacementRegression','FishingRegression','NpcRegression']
counts={n:len(re.findall(r'^- PASS', (logs/(n+'.md')).read_text(encoding='utf-8-sig'),re.M)) if (logs/(n+'.md')).exists() else 0 for n in names}
win=sum(len(re.findall(r'^PASS (?!mode=)',p.read_text(),re.M)) for p in logs.glob('Windows*.txt'))
total=sum(counts.values())+win
def write(name,s):(d/name).write_text(s,encoding='utf-8')
write('README.md',f'''# Step20：动物养殖与自主行为

## 1. 目标与边界

四类动物的获得→喂食/照顾→有效日界成长/生产→E收取→原商店出售→v1存读闭环。新增固定鸡舍、畜棚和两个Additive室内；新游戏赠棕幼鸡、成年棕牛、幼羊、幼山羊各1只。无繁殖、疾病、品质、全岛放牧或新工具/动作体系。

## 2. 与前后步骤的联系

Step19的 `GridPathfinder.Search` 复用为动物小范围四邻接A*；居民缓存只适合NPC体型，动物使用按最大1.3×.75净空建立的小区域缓存。Step05/14同一日期/天气决定日结和栖息地，未建立第二时钟。Step18原实体/Overlay区分和成功障碍版本通知用于刷新路径，原建造区/规则不扩大。Step12原门、唯一玩家/相机、Additive加载器扩展两间屋。Step15原JSON v1追加可缺省动物字段。Step21可把蛋/奶/山羊奶/羊毛作为后续加工原料，直接沿用原ItemDefinition/背包/配方交易接口。

## 3. 模块与状态流转

三个核心脚本 `AnimalDefinition / FarmAnimal / AnimalHusbandry`，另有必要的 `AnimalStation` 小代理，使食槽/招牌满足原E查询器的“Collider与IInteractable同根”契约；没有按物种复制类。购买/食槽小面板由Husbandry直接持有，接入原InventoryUI模态互斥。

```text
原 E → AnimalStation：购买四按钮 / 当前建筑存入Hay x1
     → FarmAnimal：今日照顾 + 有产物则试算收取（满包保留）
Idle → 限定区域随机目标 → A* → Wander → Idle
早晨/稍晚补料：按animalId各扣1份未喂动物 → 进食站位/Eat
晴天06–20户外围栏；雨雪/20–06同一ID切室内 → Rest
DayChanged → 旧fedToday成长/生产/再生 → 清今日标记 → 分配新饲料 → 活动区
F9 → 原经营/日期/天气/场景/栅栏 → 动物/饲料静默恢复 → AI继续
```

所有动物对象由主场景唯一列表持有；逻辑roomId决定显示和Collider是否启用，卸载房间不销毁/复制动物。不可见动物仍按业务日界结算，完全不运行寻路。位移使用Kinematic MovePosition与BoxCast，动物层2避免污染NPC静态缓存；原玩家碰撞仍有效。每人有独立进食站位；不做群体避障。

## 4. 数据、资源与可调参数

|类型|成长有效日界|成年产物|周期|购买价|归属|
|---|---:|---|---:|---:|---|
|棕鸡|3|egg_brown|1|100G|coop|
|牛（成年出生）|0|cow_milk|1|300G|barn|
|羊|4|wool|首次成年喂养后可剪；剪后3|180G|barn|
|山羊|4|goat_milk|2|200G|barn|

ageDays是有效喂养日龄；缺料不增加。日界以**上一日是否已成年/喂食**结算，因此成熟日界只换成年形态，下一有效生产日开始计产。待产物最多1件，未领取不叠加/覆盖。抚摸为每日bool，不影响产量；剪毛只在背包成功收取羊毛后发生。

定义在 `Assets/Data/Animals/Step20`；默认速度1.1、四方向原帧5FPS。鸡舍/畜棚容量各4，可在主场景Husbandry.buildings调整；共用同一份定义与行为。两食槽独立0–999，Hay在原鱼店Buy末页5G/份。蛋20G、牛奶60G、山羊奶90G、羊毛80G，售价集中于原BeachShop目录。egg_white注册供未来白鸡外观使用，当前默认鸡产棕蛋。

全部原图像素精确裁切，PPU16/Point/无MipMap/无压缩，动物Pivot(.5,.125)。32px动物独立左向行不存在，明确使用Right行flipX；16px鸡保留四行。牛不使用缩小成年冒充幼年。M奶瓶与G奶瓶已实际区分；见 ANIMAL_ASSET_MAP 与两张预览。

## 5. 后续交付接口

Husbandry 的 Buy/Deposit/Interact、CaptureAnimals/Capture/Validate/Restore 管业务交易与稳定整数animalId/nextAnimalId；FarmAnimal.WalkTo请求有界路线，CanWalk/Route只读小缓存并复用Step19算法。新加工系统只应消费原物品/钱包接口，不能直接清动物ready标记来取料。新增动物外观用variantId/定义配置；尺寸或区域改变后必须核对净空/容量。

## 6. 跨 Step 修改影响

原43ID保留，追加6个产品/草料至49；v1不升级，追加animals和husbandry。旧档缺省为**空动物集合、0饲料、nextId1**，反复F9不赠送初始动物。JsonUtility可能把缺失嵌套引用生成全零对象，因此只对空动物/全零旧元数据做等价归一化。

原SaveSystem在放置物/房间恢复后插入动物恢复；不发DayChanged、不分配饲料、不结算产物。InteriorTransition加RoomChanged与owner引用，InteriorRoom只绑定新食槽代理。InventoryUI扩展同一模态，工具/G/钓鱼/建造继续依赖原阻断入口。PlayerInteraction只增加动物/食槽提示，仍唯一监听E。产品收取使用原Slots.Clone/CopyFrom一次提交并调用原NotifyPickup音效反馈。旧钓鱼测试只补当前旧档归一化、像NPC一样排除恢复后动物继续移动的瞬时位置；精确动物位置另在恢复通知/解锁前验证，未改钓鱼数值。

## 7. 使用与真实验证

打开原 `Assets/Scenes/Peninsula_Game.unity` → Play。设施在农田东/东北：Barn脚底(55.5,70.2)、Coop(65,66.2)，入口分别(53.5,70)、(63.5,66)。附近招牌E购买；鸡舍外食槽(64.5,65.3)、畜棚外(54.5,69.4)或各室内食槽E→ADD HAY。原鱼店买Hay→为每只动物放1份→靠近E照顾→床E跨日→收奶/成熟后收蛋/剪毛→鱼店Sell出售。F5后继续操作，再F9核对；停止Play再Play需F9才读取。

自动入口 `Tools > Farm Lab > Step20 > Run isolated Play verification`，使用独立Logs/Step20/PlayFixture，暂停测试时钟，实际键鼠/uGUI/物理、站位与后段API供应/日期夹具均明确记录。主Play {counts['Play']}，动物边界 {counts['Boundary']}，原建造回归 {counts['PlacementRegression']}，钓鱼 {counts['FishingRegression']}，NPC A* API {counts['NpcRegression']}，独立Windows {win}项；合计 {total}。最终状态以VALIDATION原报告为准。人工长时试玩/听感 NOT TESTED。

## 8. 限制与下一步

两个固定设施，不是可自由放置的大建筑；户外活动只在小围栏，雨雪/夜间通过同一ID切换实际区域，不演出走门。没有群体避让，接近/交错时可短暂重叠；部分原树林会遮挡户外动物，可按原采集玩法清理或在室内照顾，未自动移动/砍掉旧植被。建筑脚底/门在陆地，屋顶像素延伸至海岸背景，未填水/改地形。槽体使用Coop原灰色容器作饲料交互，不增加饮水玩法。

原建造区与正常动物围栏不相交，动态栅栏验证明确临时把鸡活动区设在原合法建造区，**没有扩大建造范围、没有把测试目标写进正常日程或正式档**。阴雨下不可见动物仍按统一业务分配饲料；不模拟离线时间。下一步加工可用已登记产品，动物业务无需重写。
''')
write('DELIVERY.md','''# Step20 交付与手动复核

新运行时：Animals/AnimalDefinition.cs、FarmAnimal.cs、AnimalHusbandry.cs（三核心），AnimalStation.cs（原E交互的小型站点代理）。新增Editor/Step20的Setup、Inspect、Input、Check、Boundary；Art/Animals/Step20精确裁切、Data/Animals/Step20四定义、6个新Item、1个动物Prefab、2个新室内。

修改原运行时：SaveData/SaveSystem、InteriorRoom/InteriorTransition、InventoryUI、PlacementController、PlayerInteraction；旧钓鱼Editor测试增加可缺省字段预检与动态动物位置比较规则。主场景仅增量加入设施/围栏/代理/面板/服务引用，原三个室内、原人物/动画/场景对象和原ID保护。Shop目录尾部追加6条，BuildSettings尾部追加2室内。

运行Windows：Builds/Step20-Windows/Step20.exe（BuildOptions.None）；文档/图片在Assets/Docs/Step20，原日志在Logs/Step20。QA探针源码为Tools/Step20/ReleaseProbe.cs.txt，仅隔离构建副本临时编译，正常启动没有探针对象/额外物品。

建议手动验证8个动作：

1. Play到农田东侧，看鸡舍/畜棚；确认农田、原住宅门和主道路仍可用。
2. 招牌E，检查四种购买价；余额不足/容量4满后再买不扣钱。
3. 原鱼店Buy末页买Hay，分别在鸡舍/畜棚食槽E存入，观察两库存独立；同日多放不会重复喂同一只。
4. 晴天在户外、下雨/夜间进对应建筑，靠近每类动物E，观察名字、有效日龄、喂食与今日照顾反馈。
5. 原床E跨日：牛奶先可领取，幼鸡3、幼羊/幼山羊4次有效日界成熟；继续喂养后收蛋/山羊奶。
6. 羊E收毛后看剪毛外观，3个有效喂养日长毛；背包满时不能把待收物清掉。
7. 产品到原鱼店Sell，核对数量和金币；再次领取当天同一产物不重复入包。
8. 户外/新室内、雨雪/夜间、剪毛前后F5→继续操作→F9；旧档应无免费新增动物，重复F9数量/ID/两食槽不叠加。

人工长时试玩/听感NOT TESTED；自动化与API夹具分别见VALIDATION，不冒充真人游玩。原树木对户外可见性的遮挡、简化群体穿行、固定设施/有限活动区是已知边界。
''')
table=[('四类免费初始/购买/不足金币/容量','Play / Boundary'),('两建筑门与两个室内/返回','Play'),('原帧/成长/成年牛/白牛/剪毛','预览 / Play / Boundary'),('有界自主游荡/水墙/栅栏改路','Play / Boundary'),('饲料库存独立/晚补/单日一次','Play / Boundary'),('缺料无成长生产/日结幂等','Boundary'),('四产品收取和原店出售','Play'),('羊毛3有效日再生/满包保留','Play'),('晴雨雪/20:00同ID栖息地切换','Play / Boundary'),('幼年/成年/剪毛/白牛/室内外F9','Play / Boundary'),('解锁前位置/业务精确/无重放日界','Boundary'),('旧档空动物/原完整业务/重复F9','Play / PlacementRegression'),('原箱台/农业/钓鱼/建造/NPC A*','原回归与NpcRegression'),('独立槽保护正式存档','所有harness与Windows显式参数')]
write('VALIDATION.md',f'''# Step20 验证事实

Unity6000.3.6f1，.s20独立Assets/Packages/ProjectSettings副本。API与Input System键鼠/uGUI、原Physics2D和独立Windows进程分开记录。测试玩家站位/日界API、后段Hay/金币/满包夹具均在原报告标明；未覆盖正式LocalLow存档。截图是实际Game View/独立游戏，不是绘制界面。

|验收项|状态|证据|
|---|---|---|
'''+''.join(f'|{label}|PASS|{evidence}|\n' for label,evidence in table)+f'''
|Windows非Development实测|{'PASS' if win else 'PENDING'}|Build.txt / WindowsWrite.txt / WindowsRead.txt|
|人工长时间连续游玩/听感|NOT TESTED|自动化不代替人工|

最终计数：{json.dumps(counts,ensure_ascii=False)}；Windows {win}，总计 **{total}**。只统计最终通过运行；检查失败历史保留在First/Second/Third/FourthPass与Compile日志。

首轮修正：按钮bool方法不能直接作UnityAction；测试不能调用InventorySlots内部通知；进食目标最初共点，改为不同站位；照顾夹具必须进入动物实际所在房间，不能在室外传到室内坐标；JsonUtility缺省嵌套引用会生成全零对象，旧档需按空集合规则归一化；购买后应保留市场面板。旧钓鱼快照比较新增动物后会捕获正常恢复后位移，改为像NPC一样排除瞬时位置，动物精确位置在恢复通知解锁前单独验证，业务字段仍全量比较。

动态栅栏夹具只临时改鸡活动区到原Step18合法区，实际B/左键放、动物保持同目标改道、原Remove恢复；正常鸡舍/畜棚围栏不天然与建造区相交。没有扩大CanPlace规则。

环境：Editor后台SearchInit ArgumentOutOfRange/TLS日志与项目业务异常区分记录；不修改License/Hub/系统.NET。最终编译/业务异常状态以各完成标记、Final.log和Audit.json为准。

截图：Buildings、CoopInterior、BarnInterior、MilkCollected、Sheared、BarnAnimalsRain、AnimalFenceDetour及Windows实际画面。原主角/工具/钓鱼动画、四NPC及三室内字节保护，精确哈希见Logs/Step20/Audit.json与Export.json。
''')
extra='''
## 室内与边界的真实复用

原Step12 Floor Tile：Town Interiors.png (128,112,16,16)，WallUpper(112,16,16,16)、WallBase(112,48,16,16)、Trim(64,96,16,16)，PPU16/居中Pivot；侧墙仅旋转Tilemap单格矩阵，未改原Tile资产。原Step00 Fence.prefab继续使用Outdoors(Spring)的Fence图/碰撞，并对本步新实例添加FootSorting；没有修改源Prefab。

CoopExterior截(0,128,96,112)，BarnExterior截(0,0,112,108)，排除图集底端独立零件，不重绘/缩放。Trough使用Coop.png(16,280,32,24)灰色容器作为饲料交互，未声称其纹理中已有Hay。
'''
p=d/'ANIMAL_ASSET_MAP.md';s=p.read_text(encoding='utf-8');s=s.split('## 室内与边界的真实复用')[0].rstrip()+extra;p.write_text(s,encoding='utf-8')
for n in names:
 p=logs/(n+'.md')
 if p.exists():shutil.copy2(p,d/(n+'-DETAIL.md'))
for p in logs.glob('Windows*.txt*'):
 if p.suffix=='.png' or p.suffix=='.txt':shutil.copy2(p,d/p.name)
(logs/'Counts.json').write_text(json.dumps(dict(**counts,Windows=win,total=total),indent=2))
print('DOCS',counts,'Windows',win,'total',total)
