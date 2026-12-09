from pathlib import Path
import re,shutil,json
r=Path.cwd();c=r/'.s21';d=r/'Assets/Docs/Step21';o=r/'Logs/Step21'
def write(n,s):(d/n).write_text(s,encoding='utf-8')
items={re.search(r'^guid: (.+)$',p.read_text(),re.M)[1]:p.stem[:-6] if False else p.name[:-11] for p in (c/'Assets/Data/Items').glob('*.asset.meta')}
prices={items[m[1]]:int(m[2]) for m in re.finditer(r'  - item: \{fileID: 11400000, guid: (\w+), type: 2\}\n    buyPrice: \d+\n    sellPrice: (\d+)',(c/'Assets/Data/Shops/BeachShop.asset').read_text())}
inputs=['egg_white','egg_brown','cow_milk','goat_milk','strawberry','blueberry','pumpkin','wool','parsnip'];outputs=['mayonnaise','mayonnaise','cheese','goat_cheese','strawberry_jam','blueberry_jam','pickled_pumpkin','cloth','pickled_parsnip'];types=['mayo_machine','mayo_machine','cheese_press','cheese_press','preserves_jar','preserves_jar','preserves_jar','loom','preserves_jar'];minutes=[120,120,180,240,240,240,360,300,180]
write('PROCESSING_RECIPE_TABLE.md','# 真实加工配方\n\n四台机器均由原工作台 wood×8+stone×3→设备×1，原料与设备ToolKind=None、maxStack99。原49ID保留，追加12ID到61。\n\n|配方ID|机器|投入×1|产出×1|游戏分钟|原料售价→产品售价|\n|---|---|---|---|---:|---:|\n'+''.join(f'|process_{a}|{t}|{a}|{b}|{m}|{prices[a]}→{prices[b]}G|\n' for a,b,t,m in zip(inputs,outputs,types,minutes))+'\n鸡蛋/奶/羊毛直接引用Step20已登记产品；四作物来自Step06。默认鸡产棕蛋，白蛋数据配方保留并用测试夹具验证，当前无正常白鸡产白蛋取得路径，不在本步修改养殖。产品只卖不买；机器只制作不出售，原目录顺序不变。\n')
write('README.md','''# Step21：生产加工与游戏时间

## 1. 目标与边界

四台可制作/放置机器、九条静态SO配方，Idle→Processing→Ready→Idle一批加工；没有队列/燃料/离线现实生产/自动化/升级。原场景 Peninsula_Game.unity，地图与既有设施不重建。

## 2. 与前后步骤的联系

Step05同一GameTime完整日期→绝对分钟；Step06四作物与Step20蛋/奶/羊毛→原料；Step08原工作台/分页制作机器；Step09原商店出售产品；Step18原合法区/碰撞/占格/回收→机器实例；Step15原JSON v1 placedRecords→加工状态；Step16同Canvas模态/颜色/拾取音。Step22可调用TryStart/TryCollect，使用原背包事务，不能跳过检查或复制定时系统；本步没有自动投料/收货。

## 3. 模块与状态流转

ProcessingRecipe仅静态ID、机器类型、输入输出及数量、游戏分钟。ProcessingMachine实例保存Recipe/StartMinute，State由当前绝对时间推导。绝对分钟=完整年季日×1440+扩展MinuteOfDay，不取小时模，不用DateTime/Time.deltaTime。TimeChanged只刷新标记/打开面板；访问、Capture与Restore不需要逐帧扣计时。ProcessingUI只管四行选择/开始/进度/收取。与原PlayerInteraction同根Collider，仍唯一E入口。

投料用Slots.Clone→TryRemoveItem→CopyFrom回调同时写配方/开始时刻；收取先整笔试加，再CopyFrom回调清配方。满包保持Ready，重复按钮不再扣/领。两台机器持有独立字段，SO无运行状态。开始与收货沿原NotifyPickup播放声音，完成用产品小标识，不添加新音源。

## 4. 配置与数值

Data/Processing/Step21九ProcessingRecipe与四PlaceableDefinition，Data/Recipes/Step21四工作台配方。可调durationGameMinutes/inputCount/outputCount；售价只在原BeachShop目录，不在UI硬编码。机器材料wood8+stone3。占地蛋黄酱/罐1×1、压榨/织布2×1，外观与碰撞分开，原16PPU/Point/脚底排序。精准裁切/替代声明见PROCESSING_ASSET_MAP与预览；价格详见配方表。

## 5. 后续业务接口

ProcessingMachine.TryStart(ProcessingRecipe)、TryCollect()返回是否整笔成功，RefreshState()只刷新表现；机器Busy/满包/原料不足不消耗资产。Bind显式注入SaveSystem/ProcessingUI，无全场扫描。处理记录仍属于PlacedObject；不要创建第二份MachineSave列表或通过移除实例取走未完成资产。

## 6. 跨 Step 修改与兼容

PlacedRecord只增加processingRecipe与processingStart(long)，缺省空/0=Idle；状态和输出由配方/结束时间推导，避免保存两份矛盾数据。SaveSystem恢复原时间后，Placement.Restore重建并Bind，再Restore加工记录，刷新Ready，没有扣料/发货。预检拒绝未知配方、未来/负时间、非机器夹带加工状态。Placement.Remove与预览拒绝Processing/Ready；原回收满包掉设备规则沿用。InventoryUI把加工面板纳入原模态与Esc/I/Tab关闭；F9/转场/走远时关闭。原ID、五室内、NPC/角色动画/养殖代码保持。

## 7. 使用与验证

打开 Assets/Scenes/Peninsula_Game.unity→Play。采集木8石3→农舍东侧原工作台E→末页选择设备并制作。将设备移到前8快捷格，1–8选中，B进入建造，原合法区x27…36/y62…69中绿色格左键放；Shift左键回收空闲设备，Esc退出。靠近E→选择配方→START PROCESSING；正常走动/进屋/睡觉让游戏时间推进，Ready后E→COLLECT→原鱼店Sell出售。F5/F9沿用，重启后按F9恢复。

真实验证、夹具边界、失败与未测见VALIDATION。测试全部独立Logs/Step21槽，正式LocalLow不参与。Tools/Step21/Probe.cs.txt为显式CLI探针源，仅隔离副本临时导入；正常启动不创建探针。各运行命令/日志留在Logs，截图为真实Play/Windows画面，非绘制演示。

## 8. 限制与下一步

专用压榨机/织布机外观为原图构件组合，瓶罐产品有替代，详见预览。默认白蛋无玩家取得路径，正常蛋黄酱用棕蛋；九数据配方均单独验证，不扩做白鸡。可放置范围完全沿用Step18；无室内机器，无群体自动化。改时间/日历长度或删除正在用的配方会改变已有批次解释，不提供旧配方数值迁移。人工长时试玩/听感未测试。
''')
write('DELIVERY.md','''# Step21 交付

新增三个运行时文件ProcessingRecipe/ProcessingMachine/ProcessingUI；四Prefab、四PlaceableDefinition、九ProcessingRecipe、四CraftingRecipe、十二Item、十二裁切PNG及Step21原生Editor增量生成/配置检查。修改InventoryUI、PlayerInteraction、PlacedObject、PlacementController、SaveData、SaveSystem；主场景仅UI/引用与注册数组增量、原Shop尾部追加八产品。没有修改GameTime、动物、NPC、工具/钓鱼算法或旧室内。

运行：原Peninsula_Game场景；Windows为Builds/Step21-Windows/Step21.exe。材质/碰撞/footprint见新Prefab与Placeable；时间/数量见ProcessingRecipe；售价见BeachShop。

建议手工复核：

1. 采集木石，在原工作台末页制作四机器。
2. 快捷栏选设备，B/左键合法放置；水/门/农田拒绝。
3. E选择背包原料、开始，连点不再扣料。
4. 两台同类错时投料，进屋、睡觉返回核对进度。
5. Ready标识→E收取，满包保留，忙碌/待领不能Shift回收。
6. 原鱼店Sell出售，核对金币及堆叠。
7. 加工中/完成/收取后分别F5→退出→F9，重复读档。
8. 小窗口文字、美术替代可辨性、声音、长期经营手感仍请人工确认。

截图、真实结果与隔离路径见VALIDATION。测试输入使用Input System/uGUI，材料/时间与站位夹具明确标示，不冒充人工连续试玩。
''')
status=[]
for name in ['Play','Windows-write','Windows-read','Windows-idle']:
 p=o/(name+'.txt');s=p.read_text() if p.exists() else '';status.append((name,'PASS' if s.startswith('PASS') and not re.search(r'^FAIL ',s,re.M) else 'PENDING/FAIL',len(re.findall(r'^PASS (?!phase=)',s,re.M))))
write('VALIDATION.md','''# Step21 真实验证

Unity6000.3.6f1；独立.s21 Assets/Packages/ProjectSettings；独立Logs/Step21/PlayFixture和WindowsFixture/save_01.json。原SaveSystem启动时打印正式槽路径是初始日志，探针随后设置TestDirectory，所有测试F5/F9/床自动保存均在独立槽。

测试供应木石/原料、玩家站位、原时钟API逐tick推进属于夹具；真实E、工作台Craft按钮、B/左键放置、加工选择/开始/收取、商店出售按钮、床E、F5/F9通过实际Input System/uGUI执行。九配方其余产品也经原Shop.Sell事务验证价格/数量，没有把API夹具写成手工游玩。

|运行|状态|通过项数（含通用入口检查）|
|---|---|---:|
'''+''.join(f'|{n}|{state}|{count}|\n' for n,state,count in status)+'''
Play/Windows write覆盖四制作与真实放置、九配方单次扣料/到时/手动收取/原店出售、非法放置、Processing/Ready禁止拆除、满包保留、两同类不同原料/时刻独立生产、跨季年绝对分钟、非法记录拒绝、重复F9与Step20旧档。Windows read在独立新进程恢复90分钟剩余，真实门/床E跨日后Ready，保存待领/再次加载再收取并保存Idle；第三进程Idle核对成品仅在背包，重复F9无复制。

回归：PlacementRegression.md为原建造/箱子/工作台/旧完整存档真实入口；FishingRegression.md为原钓鱼全流程；NpcRegression.md为原真实地图A* API。具体最终标记以日志为准，未运行不算通过。原资源保护最终以Audit.json为准。

失败历史：首轮夹具一次AdvanceTime跨多个小时触发原时钟长帧日界截断，导致南瓜未到时并影响下一配方，已改原时钟逐tick推进；业务计时算法无改动。Windows首次读档探针使用过时的房门站位而未进入，随后空引用；修为读取实际InteriorDoor位置，保留首轮日志。Editor生成ShopEntry为struct，初稿调整局部副本不会保存价格；修为索引回写并由原生检查保证产品高于原料。没有隐藏这些失败。

环境：后台Editor SearchInit ArgumentOutOfRange、Windows退出ComputeBuffer析构警告分别保留；不声称Console零警告，不修改License/Hub/.NET。编译与业务通过看完成标记。人工长时间连续游玩、听感与全部画幅NOT TESTED。

截图包括Craft-0…3、Placed、Processing、Ready、Sold、IndependentBatches、LoadedProcessing、SleepReady、Collected。Windows进度条已改Unity内置UI精灵，Play早期截图可能保留旧布纹条，仅展示UI迭代。
''')
write('STATUS.md','# Step21 状态\n\n实现：四机器、九配方、原合成/放置/背包/商店/时间/v1存档。\n验证：'+', '.join(n+' '+s for n,s,_ in status)+'。\n人工长时试玩/听感待复核；美术替代、白蛋取得限制见README。\n下一步：Step22仅复用TryStart/TryCollect，尚未实现自动化。\n')
for p in o.glob('*.png'):shutil.copy2(p,d/p.name)
for n in ['Play.txt','Windows-write.txt','Windows-read.txt','Windows-idle.txt','PlacementRegression.md','FishingRegression.md','NpcRegression.md']:
 p=o/n
 if p.exists():shutil.copy2(p,d/n)
print(status)
