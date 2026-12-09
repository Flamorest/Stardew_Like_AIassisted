from pathlib import Path
import hashlib,json,shutil
r=Path.cwd();o=r/'Logs/Step23';b={p.relative_to(r).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for f in ['Assets','Packages','ProjectSettings'] for p in (r/f).rglob('*') if p.is_file()};(o/'Baseline.json').write_text(json.dumps(b));d=r/'Assets/Docs/Step23';d.mkdir(parents=True,exist_ok=True);shutil.copy2('C:/Users/sunsh/Downloads/Step23_Procedural_Mine_Combat_Codex.md',d)
(d/'AUDIT.md').write_text('''# Step23 实现前审计

未找到AGENTS.md；Step22未实现，不假定存在自动化。Step21四Prefab在Prefabs/Processing/Step21，保留GUID/逻辑占格/配方，仅用PrefabUtility编辑Sprite与移除旧组合标识。已有ore/stone，新加铜铁水晶与普通剑。

PlayerToolController唯一左键与动画接触事件，IToolTarget供MineRock；剑作为普通Item，走同一控制器的特殊分支并复用Hoe挥动时间轴，接触时通知PlayerCombat，不另监听鼠标。PlayerMovement2D/Animator/四向行走完全沿用。无Health，增加轻量HP在PlayerCombat内。

现有InteriorTransition/InteriorRoom Additive原玩家/相机复用，矿洞一份房间配置，MineLevel在Bind时生成并接入恢复顺序。矿洞坐标512起，SaveRoom登记；旧五室内不改。SaveData追加可缺省mine，按种子/楼层/岩石HP与敌人HP差异重建，原drops保存当前未拾取物。切层/离开销毁当前未拾取洞内掉落（明确规则），已入包保留。GridPathfinder.Search纯算法可复用，无第二A*。

基线Logs/Step23/Baseline.json，.s23独立副本原生Unity生成资源与验证；不运行旧Setup，不写正式存档。先验图与150张地图逻辑检查，再实现采矿/战斗/存读档。未经运行项目不宣称通过。
''',encoding='utf-8')
c=r/'.s23';assert not c.exists()
for f in ['Assets','Packages','ProjectSettings']:shutil.copytree(r/f,c/f)
print('prepared',len(b))
