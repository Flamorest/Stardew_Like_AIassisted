from pathlib import Path
import json,shutil,re
r=Path.cwd();c=r/'.s18';d=r/'Assets/Docs/Step18';rows=json.loads((r/'Tools/Step18/assets.json').read_text())
old={'wood_fence':'source atlas Sprite via Step00/Fence.prefab','flower_pot':'Assets/Art/Interiors/Step12/Plant.png','placed_chest':'source atlas Sprite via Step00/Crate.prefab','placed_workbench':'source atlas Sprite via Step00/Crate.prefab','wood_table':'Assets/Art/Interiors/Step12/Table.png','wood_chair':'Assets/Art/Interiors/Step12/Chair.png','sofa':'Assets/Art/Interiors/Step12/Sofa.png','bookshelf':'Assets/Art/Interiors/Step12/Bookcase.png','rug':'Assets/Art/Interiors/Step16/GreenRug.png','indoor_plant':'Assets/Art/Interiors/Step12/Plant.png'}
asset=['# 放置素材映射','','原PNG本次未改，Furniture.png980×1488、Walls & Floors.png256×848。编号图来自真实源RGBA精确裁切，生产图标优先复用已有Sprite；仅新增两张16×16路面及12张地毯16×16分块。无AI/重绘/下载。','', '![实际素材编号](PLACEMENT_ASSET_PREVIEW.png)','','|ID|源PNG|左上x,y,w,h|生产Sprite/来源|PPU/Pivot|占地/允许区域|碰撞世界尺寸|目标|','|---|---|---|---|---|---|---|---|']
for row in rows:
 id=row['id'];ground=row['kind']==0;foot=row['footprint'];pivot='(.5,.5)' if ground else '(.5,.125)' if id in ['wood_fence','placed_chest','placed_workbench'] else '(.5,0)';sprite=old.get(id,'Assets/Art/Placement/Step18/'+id+'.png');target='Data/Placement/Step18/'+id+('_0.asset (+rug1..11)' if ground else '.asset / Prefabs/Placement/Step18/'+id+'.prefab')
 asset.append(f'|{id}|{row["source"]}|{row["rect"]}|{sprite}|16 / {pivot}|{foot} / {row["scene"]}|'+('None' if ground else f'{foot[0]*.85:.2f}×.70, foot collider')+'|'+target+'|')
asset+=['','箱子图标复用旧Crate，原Sprite32×32，实例Renderer/Collider根缩放.5后绘制1×1；工作台继续复用旧Step08同款Crate图案（不是专门新绘工作台）。沙发48px宽所以占3×1；地毯64×48所以占4×3，不能把建议格数当裁切尺寸。家具视觉可高于占地，底部Collider只覆盖脚区。','', '地毯块n=cy*4+cx，cx0..3/cy0..2自下向上；源Furniture左上矩形(16cx,1392+16(2-cy),16,16)，统一中心Pivot。沿用GreenRug全图作背包图标/预览，12 Tile分别写Overlay，无碰撞。','', '所有Prefab inactive保存，运行时绑定原StorageUI/CraftingUI后才激活，避免把场景引用塞进Prefab。完整12条JSON坐标见根Tools/Step18/assets.json。']
(d/'PLACEMENT_ASSET_MAP.md').write_text('\n'.join(asset)+'\n',encoding='utf-8')
data=['# 数据与持久化映射','','旧31 ID/工具序号0..5不变，只追加12 ItemDefinition（maxStack99），合成仍使用wood/stone；原工作台四条配方前缀不动，追加12条并用原四行分页。鱼店26条前缀不动，追加12放置品和已有axe/pickaxe的50G购买入口，普通Release不依赖F8。','', '|Item ID|类型/场景|footprint|配方ID/材料→1件|购买G|','|---|---|---|---|---|']
for row in rows:data.append(f'|{row["id"]}|'+('GroundTile' if row['kind']==0 else 'SolidPrefab')+f' / {row["scene"]}|{row["footprint"]}|build_{row["id"]}: wood×{row["wood"]}, stone×{row["stone"]}|{row["price"]}|')
data+=['','PlaceableDefinition/Tile位于Assets/Data/Placement/Step18；配方位于Data/Recipes/Step18，Prefab位于Prefabs/Placement/Step18。原ItemDefinition不新增工具枚举，PlacementController.definitions按item引用查询。','', 'SaveData.version仍1，新增可选List<PlacedRecord> placedRecords：sceneId（户外空串/农舍Farmhouse_Interior）、itemId、cellX/cellY（当前Grid局部锚点格）、layer（0地面/1实体）、chestItems（仅箱子24个SlotSave）。旧JSON缺字段归一为空列表；旧固定chests仍恰好2个。无GameObject/Tile/Prefab引用入盘。','', '位置身份由sceneId/layer/锚点描述，占地按SO扩展所有格；当前版本一格只允许一个本系统条目，地毯与家具也不叠放。列表预检拒绝未知ID、越界/保护格、重复/部分重叠、非法层及箱槽数量；先验证再清理。F9恢复先清理旧实例/Overlay，原Additive恢复到位后静默Spawn，不扣料/返还/制作/领奖。','', '动态箱子chestId=placed_{sceneId}_{x}_{y}，Slots每个实例独立，内容仅随placedRecords保存，不加入旧固定箱数组。新工作台绑定旧库存/配方/UI并将Crafted转发原工作台通知，从而复用GameAudio。']
(d/'PLACEMENT_DATA_MAP.md').write_text('\n'.join(data)+'\n',encoding='utf-8')
readme='''# Step18 建造与物品放置

## 1. 本步目标与边界

12种数据配置、两种放置载体、格网预览/校验、拆除回收、动态箱台与JSON恢复。只开放指定农场区及主角农舍，海滩公共区域/鱼店/居民家不能放置；固定床/厨房/两箱等不在可拆列表。没有旋转、建筑升级或大型装修系统。

## 2. 与前序步骤的联系

复用Step02背包AddItem/TryRemoveItem、原Spawner满包落地；Step07 StorageChest/StorageUI及24槽；Step08原交易式合成与四行UI（加分页）；Step12同玩家/Additive门与农舍格网；Step15同SaveSystem/v1并加可缺省记录；Step16深绿金色UI/原两音源；Step17旧31物品、鱼竿九鱼和Step17P/Rival动作全保留。

## 3. 模块与流程

PlaceableDefinition配置→B模式选中快捷栏物品→当前Grid.WorldToCell/GetCellCenterWorld吸附→CanPlace逐格判区域/保护区/原地形/占用/碰撞→只在成功时扣1→Overlay或inactive Prefab绑定激活。Shift左键只查询本系统占用表，不会拆固定家具；非空箱拒绝回收，满包走原Spawner恰好掉1。

三核心运行文件在Scripts/Placement：PlaceableDefinition（含小型Zone配置）、PlacementController（预览、占用表、放拆与记录）、PlacedObject（实例身份与原箱台绑定）。所有放置根和两张Overlay常驻主场景，农舍使用与原Grid对齐的160,0原点；逻辑sceneId/局部格独立。这样Additive静态房间卸载不会销毁摆放，不改三个室内文件。输入仍读当前房间实际Grid，鼠标世界坐标固定Z=0，避免把相机-10平面当Tilemap格。

## 4. 文件与可调参数

Data/Placement/Step18配置item/kind/allowedScene/footprint/prefab/groundTiles/visualScale/removable。PlacementController Inspector的zones暴露原点、bounds、protectedCells和overlay；reach默认5世界单位。农场区RectInt(27,62,10,8)，保留y64通道和原工作台周边；耕作区38..49在开放区之外。农舍RectInt(1,1,14,8)，保护中央双格门路、床边及厨房，其他固定物/玩家/NPC用真实Physics2D检测。

地面仅写PlacedGround，不碰原地形；室外排序-250、室内-70（原地板-400、固定地毯-80），实例用原FootSorting。原Prefab/Sprite/碰撞和角色大小不改。12条来源、视觉尺寸和碰撞见PLACEMENT_ASSET_MAP，配方/售价/存档见PLACEMENT_DATA_MAP。

Editor菜单Tools/Farm Lab/Step18/Setup incrementally只首次创建。检测已有PlacementController后直接返回，保护手工数据与UI；Final检查重复Setup内存改动仍保留，不跑任何旧Setup。改变农舍原点时须同步zone.origin与overlay格网配置。

## 5. 后续交付接口

Definition(itemId)、CanPlace(def,sceneId,cell,out reason)、TryPlace、Remove、At、Capture/ValidateRecords/Clear/Restore可直接供后续步骤调用。可在稳定ID不变的前提下增家具；旋转需扩展可选方向字段并同步footprint/占用/预览，当前未实现。改变旧定义footprint需考虑既有记录，不能静默改ID或另建存档服务。

## 6. 跨Step修改影响

旧运行时7文件最小桥接：InventoryUI打开界面取消预览；PlayerToolController/PlayerDropInput在B模式不再使用工具/丢物；CraftingStation去掉固定4配方限制并保留原交易与Crafted；CraftingUI原4行分页；SaveData新增普通可选DTO，SaveSystem在原Capture/Validate/Restore接入。StorageChest、交易、农业、NPC/任务/天气和钓鱼代码不改。

B未占用：左键放、Shift左键拆、右键/Esc退、1–8选物。I/Tab/J/E、睡觉/日期/转场/恢复会结束预览，UI右键分堆保持；F5/F9在建造预览时取消模式再存取，在工具/钓鱼中仍Busy。箱子实例不注册入旧固定数组，没有双重序列化。

## 7. 验证与最短操作

真实Input System从300G空包出生、WASD进鱼店买50G斧/镐、回农场实际采木石→原工作台分页制作5栅栏→B放5/Shift拆2；之后明确API材料/摆位夹具覆盖12类、箱台、边界和存读档。额外重跑既有海/池塘完整钓鱼与九鱼JSON回归。精确PASS/FAIL/NOT TESTED与原始日志见VALIDATION。

普通游戏可以直接在鱼店购买12类物品（不必先获得工具）；或购斧镐采材后在原工作台制作。购一件→放进前8快捷格→走到农场西侧指定区域或农舍→数字选中、B→绿色左键，红色查看原因；Shift左键回收，非空箱先E清空。E操作新箱/工作台沿用原UI。F5后多放/拆一件，再F9确认恢复；进出农舍不丢家具。

Windows非Development包为Builds/Step18-Windows/Step18.exe；测试通过命令行使用Logs隔离槽，普通启动不创建QA对象。原正式存档未覆盖。人工试玩/听感NOT TESTED。

## 8. 限制与后续优化

第一版不能旋转、叠放地毯与家具或在公共区域施工；范围/保护格刻意保守，没有每帧寻路防堵算法。工作台沿用原箱形图案，室外花盆与室内盆栽复用同款Plant；来源已明示。动态物件不增加四季换色/灯光系统。农舍放置物逻辑属于农舍，但Unity对象由主场景持有，这是避免卸载丢失并保护原室内文件的有意实现选择。人工布局手感仍需用户试玩。\n'''
(d/'README.md').write_text(readme,encoding='utf-8')
v=['# Step18 验证','','严格区分自动输入与API夹具；人工试玩/听感NOT TESTED。所有F5/F9及睡觉写盘在Logs/隔离槽，不覆盖正式存档。','']
for label,file,marker in [('完整建造Play','Play','STEP17_Placement_COMPLETE failures=0'),('边界/实际箱台存取','Boundary','STEP17_PlacementBoundary_COMPLETE failures=0'),('既有钓鱼回归','FishingRegression','STEP17_Fishing_COMPLETE failures=0')]:
 log=(r/f'Logs/Step18/{file}.log').read_text(encoding='utf-8',errors='replace');assert marker in log and 'STEP17_CHECK FAIL' not in log and 'error CS' not in log
 v.append(f'- PASS：{label}，{log.count("STEP17_CHECK PASS ")}断言；根Logs/Step18/{file}.log。')
for name in ['Play','Boundary','Fishing']:
 source=r/f'Logs/Step18/{name}.md'
 if source.exists():shutil.copy2(source,d/(name+'-DETAIL.md'))
for p in (c/'Assets/Docs/Step17').glob('Step18-*.png'):shutil.copy2(p,d/p.name)
for phase in ['Write','Read']:
 p=r/f'Logs/Step18/Windows{phase}.txt'
 if p.exists():assert p.read_text().startswith('PASS');v+=['',f'## Windows {phase} 非Development实际进程','','摆位/暂停日历为API夹具，购买/按B/鼠标放拆/F5/F9为真实输入，无材料/物品/金币注入。','','```text',p.read_text(),'```']
for p in (r/'Logs/Step18').glob('Windows*.txt-*.png'):shutil.copy2(p,d/p.name)
v+=['','## 实际证据','', '![室外有效预览](Step18-Outdoor-Green.png)','','![室外无效预览](Step18-Outdoor-Red.png)','','![室内家具](Step18-Interior.png)','','![重进屋](Step18-Reentered.png)','','![读档后](Step18-Loaded.png)','','- 原生最终配置/四场景/幂等检查与保护清单：根Logs/Step18/Final.log、Audit.json；以实际标记为准。','- 已知环境日志：Unity Editor Search初始索引异常与后台证书提示，游戏测试继续完成；修正过的测试枚举器编译错误、鼠标Z平面问题的首次日志保留，没有隐瞒失败。']
(d/'VALIDATION.md').write_text('\n'.join(v)+'\n',encoding='utf-8')
(d/'DELIVERY.md').write_text('''# Step18 交付

新增3个运行时文件：PlaceableDefinition/PlacementController/PlacedObject。修改7个桥接文件：InventoryUI、PlayerToolController、PlayerDropInput、CraftingStation、CraftingUI、SaveData、SaveSystem。无新管理器/存档服务/背包系统；新箱子与工作台复用原组件、UI、槽和交易。

新增12定义/12 Item/12配方/9 inactive实体Prefab/14无碰撞Tile及14个真实派生16px PNG。其余图标直接引用旧Sprite，工作台复用原Crate图案；12类来源和尺寸以PLACEMENT_ASSET_MAP/PLACEMENT_DATA_MAP为准。主场景增量接线、Overlay/预览/帮助/两颗分页按钮，原三个室内及其固定家具文件字节不改。原始PNG与既有meta、旧动画、旧31 Item/16配方前4条/26商品前缀保护结果见根Audit.json。

新游戏正常获取：鱼店购买放置品或50G斧/镐→采材→原工作台分页制作。实际Play跑通5栅栏制作/放5拆2、两种无碰撞路、农舍6类、动态箱独立/非空禁止拆/满包掉1、原UI实际存取/制作、睡觉、跨场景、新旧JSON及重复F9。旧钓鱼完整回归和Windows非Development放置→保存→重启读取的原始结果见VALIDATION，人工NOT TESTED。

已知边界：区域较保守、不能旋转/公共区域施工/地毯家具叠放，无四季动态家具换色。逻辑室内对象与Overlay由主场景持有，使用对齐原点与局部Grid坐标；不因此修改原室内Scene。扩大范围需同步保护门/床/固定设施，未做全图BFS。

最短复测：买/制作放置物→前8格选中→B看绿/红完整占地→左键放、Shift左键拆、右键/Esc退→E试新箱/工作台→农舍摆家具再进出→F5、多放一件、F9并重复→重启读取。普通包Builds/Step18-Windows/Step18.exe，旧构建保留。\n''',encoding='utf-8')
base=(r/'Logs/Step18/RootREADME-Before.md').read_bytes();root=r/'README.md';assert root.read_bytes().startswith(base);root.write_bytes(base+'\n\n## Step18 建造与放置\n\n12种可购买/制作条目，B预览、左键放置、Shift左键回收、右键/Esc退出；仅农场指定区与农舍。动态箱台复用原UI，旧JSON v1增加可缺省placedRecords，进出农舍和重复F9不叠加。数据、素材、真实验证与限制见[Step18](Assets/Docs/Step18/README.md)。新版Builds/Step18-Windows/Step18.exe；原动作、物品和室内布局保留。\n'.encode('utf-8'))
arch=r/'ARCHITECTURE.md';contract=r/'INTERFACE_CONTRACT.md'
assert not arch.exists() or 'Step18' in arch.read_text(encoding='utf-8');assert not contract.exists() or 'Step18' in contract.read_text(encoding='utf-8')
arch.write_text('# 架构边界（Step18增量）\n\n原Step00–17架构详见各Step文档。Step18仅增加Placement的配置→控制器→实例三层，复用原库存/箱/合成/交易/音频。\n\nPlacementController持有占格字典与玩家对象列表；Grid负责坐标，Zone负责范围/保护区，CanPlace负责一次规则检查。Prefab inactive实例先绑定原场景服务再激活。主场景持有对象/Overlay，农舍局部坐标用明确原点映射，Additive静态房间原文件不变。\n\nSaveSystem依次校验→Capture/原写盘→恢复原位置场景→Placement静默重建。动态箱数据只属于placedRecords，固定箱仍旧数组，避免重复保存。旧31物品/数字工具枚举及原交易/天气/任务算法没有重写。\n',encoding='utf-8')
contract.write_text('# 接口契约（Step18增量）\n\n- AddItem返回剩余数量；TryPlace成功后才扣1，非法格/无库存不改变世界。GroundTile只写Overlay，Remove不能改原地表。多格先全格校验再一次提交。\n- At仅返回本系统实例，固定家具永远不可拆；非空新箱必须清空。Remove回包失败时原Spawner只掉剩余1件。\n- B模式占用世界左键；UI/工具/钓鱼/日期/转场禁入并清预览。E先退出建造再交互，UI右键分堆不被抢占。\n- placedRecords可缺省且version仍1；sceneId/layer/局部锚点与定义footprint解释位置。Clear/Restore无消耗、返还、制作、奖励或跨日事件。动态箱用原SlotSave24槽，不加入固定chests。\n- CraftingStation允许非空配方数组；CraftingUI仍四行，通过Page映射当前配方索引。新工作台转发原Crafted通知，不复制结算。\n- Zone.origin必须与实际房间Grid原点一致；扩大bounds/修改footprint应考虑已有记录和保护格，当前无自动迁移/旋转。\n',encoding='utf-8')
shutil.copytree(d,c/'Assets/Docs/Step18',dirs_exist_ok=True);print('Step18 documents and production/native evidence saved')
