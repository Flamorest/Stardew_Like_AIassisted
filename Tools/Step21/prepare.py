from pathlib import Path
import hashlib,json,shutil
r=Path.cwd();o=r/'Logs/Step21';o.mkdir(parents=True,exist_ok=True)
assert not (o/'Baseline.json').exists()
b={p.relative_to(r).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for f in ['Assets','Packages','ProjectSettings'] for p in (r/f).rglob('*') if p.is_file()};(o/'Baseline.json').write_text(json.dumps(b,indent=2))
d=r/'Assets/Docs/Step21';d.mkdir(parents=True,exist_ok=True);shutil.copy2('C:/Users/sunsh/Downloads/Step21_Production_Processing_System_Codex.md',d)
(d/'AUDIT.md').write_text('''# Step21 实现前审计

GameTime.TimeChanged/DayChanged与RestoreState/RefreshDisplay是真实时间入口，扩展日界可到26:00；绝对分钟按年/季/日×1440+MinuteOfDay（不取模），使用long。默认早晨06:00，下一日06:00仍单调。不使用现实时间。

InventorySlots.Clone/TryRemoveItem/AddItem/CopyFrom支持整笔事务；CraftingStation.TryCraft与CraftingUI原分页追加4配方；ShopStation原目录只追加产品Sell。原49ID保留，Step20已落地且293检查通过，egg_white/egg_brown/cow_milk/goat_milk/wool存在，默认鸡产棕蛋，白蛋保留数据配方。

Step18 PlacedObject按sceneId/cell占格，PlacedRecord保存定义与箱槽；本步仅追加recipeId/startMinute，两者空/0即Idle。Restore在时间恢复之后重建实例，Bind显式注入原game/UI，不扫描世界。Remove先拒绝非Idle机器。原合法区域/保护通道不扩大。

UI增加同Canvas深绿金字小面板，InventoryUI唯一模态阻断接入；IInteractable仍由原PlayerInteraction监听E。产品NotifyPickup沿用Step16声音。约三个运行时脚本：ProcessingRecipe静态SO、ProcessingMachine实例FSM、ProcessingUI显示与配方选择。

基线Logs/Step21/Baseline.json；.s21独立原生Unity副本验证/生成资源，旧Setup不执行；原PNG/meta/场景块保护。正式LocalLow不用于测试。素材预览先生成并实看，无法确认专用品以替代明确记录。未运行检查不宣称通过。
''',encoding='utf-8')
c=r/'.s21';assert not c.exists()
for f in ['Assets','Packages','ProjectSettings']:shutil.copytree(r/f,c/f)
print('BASELINE',len(b),'CLONE',c)
