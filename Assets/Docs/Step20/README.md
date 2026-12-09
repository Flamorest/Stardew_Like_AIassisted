# Step20：动物养殖与自主行为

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

自动入口 `Tools > Farm Lab > Step20 > Run isolated Play verification`，使用独立Logs/Step20/PlayFixture，暂停测试时钟，实际键鼠/uGUI/物理、站位与后段API供应/日期夹具均明确记录。主Play 58，动物边界 42，原建造回归 42，钓鱼 83，NPC A* API 40，独立Windows 28项；合计 293。最终状态以VALIDATION原报告为准。人工长时试玩/听感 NOT TESTED。

## 8. 限制与下一步

两个固定设施，不是可自由放置的大建筑；户外活动只在小围栏，雨雪/夜间通过同一ID切换实际区域，不演出走门。没有群体避让，接近/交错时可短暂重叠；部分原树林会遮挡户外动物，可按原采集玩法清理或在室内照顾，未自动移动/砍掉旧植被。建筑脚底/门在陆地，屋顶像素延伸至海岸背景，未填水/改地形。槽体使用Coop原灰色容器作饲料交互，不增加饮水玩法。

原建造区与正常动物围栏不相交，动态栅栏验证明确临时把鸡活动区设在原合法建造区，**没有扩大建造范围、没有把测试目标写进正常日程或正式档**。阴雨下不可见动物仍按统一业务分配饲料；不模拟离线时间。下一步加工可用已登记产品，动物业务无需重写。
