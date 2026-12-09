from pathlib import Path
import hashlib,json,shutil
r=Path.cwd();out=r/'Logs/Step20';out.mkdir(parents=True,exist_ok=True)
assert not (out/'Baseline.json').exists()
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
b={p.relative_to(r).as_posix():h(p) for f in ['Assets','Packages','ProjectSettings'] for p in (r/f).rglob('*') if p.is_file()}
(out/'Baseline.json').write_text(json.dumps(b,indent=2))
d=r/'Assets/Docs/Step20';d.mkdir(parents=True,exist_ok=True);shutil.copy2('C:/Users/sunsh/Downloads/Step20_Animal_Husbandry_System_Codex.md',d)
(d/'AUDIT.md').write_text('''# Step20 实现前审计

已读取根README/ARCHITECTURE/INTERFACE_CONTRACT，Step05/08/09/12/14/15/18/19文档与关键代码。

- GameTime.DayChanged在完成新日期后通知；日界动物按旧fedToday结算，再清标记、分配今日饲料，用年月日幂等标记；RestoreState不发日界。
- PlayerWallet.TryChangeCoins(long)、PlayerInventory/InventorySlots现有克隆试算/整笔提交，ShopCatalog/ShopStation保留原交易。动物购买用原钱包和简单4按钮，不重做商店；hay/产品追加原目录。
- 原PlayerInteraction唯一E入口要求Collider与IInteractable同根。动物/食槽/招牌复用它与InteractionUI；不另监听E。购买小面板接入InventoryUI的原模态互斥。
- InteriorTransition.UseDoor/RestoreLocation、InteriorRoom.Bind/entry/exit/cameraBounds已明确；新增两个房间并注册SaveRoom，旧三室内文件保护。活动区切换需要在原转场完成时通知，读档期间须静默。
- Step19 GridPathfinder.Search是公开4邻接A*算法，可接动物有界可站缓存；共享NPC缓存只适合.65×.4尺寸，不直接用于成年牛。动物复用算法，独立围栏/室内小范围净空；不改NPC路线/角色。
- Step18 Placement.Objects/At、ObstaclesChanged可复用，户外只读sceneId为空的SolidPrefab；Overlay不挡路。现有建造区27..36/62..69及保护通道不扩大。
- SaveSystem显式43items/3rooms/4NPC/58resources。v1追加可缺省动物集合、两食槽、nextAnimalId和lastProcessedDate；旧档无字段为空，不再创建赠送动物。恢复时先资源/放置/房间，再动物业务，最后AI，不触发喂养/结算。
- 约三个核心动物脚本：AnimalDefinition、FarmAnimal、AnimalHusbandry；购买/食槽小代理和UI如需独立文件才增加，不按物种复制类。

素材实际差异：鸡/幼鸡64×112，牛/羊/山羊128×160；Coop64×336，Farm Buildings919×412。牛虽另有Calf原图，遵任务书只做成年牛。指定Harvested Crops…Objects图集当前不存在（此前Step06也记录缺失），1.png是680×696空面板，不能冒充产品图集；已询问图标使用现有明确占位或本地路径。先完成动物/建筑逐格预览再生成正式Sprite。

保护：先记录Logs/Step20/Baseline.json，.s20复制Assets/Packages/ProjectSettings作独立原生Unity编辑/验证；保留所有既有PNG/meta/旧场景块，旧Setup不执行。正式LocalLow存档不写，测试独立槽。所有未运行检查一律不宣称通过。
''',encoding='utf-8')
c=r/'.s20';assert not c.exists()
for f in ['Assets','Packages','ProjectSettings']:shutil.copytree(r/f,c/f)
for f in ['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md']:shutil.copy2(r/f,c/f)
print('BASELINE',len(b),'CLONE',c)
