"""Preflight protected files, scene deltas, tested sources and results before copying any Unity asset."""
from pathlib import Path
from PIL import Image
import json,hashlib,re,shutil,sys
r=Path.cwd();c=r/'.s15';scene='Assets/Scenes/Peninsula_Game.unity';b=json.loads((r/'Logs/Step15-Baseline.json').read_text())
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Economy/PlayerWallet','Farming/FarmField','Gathering/GatherableResource','Interaction/NpcInteractable','Interiors/InteriorTransition','Inventory/InventoryDebugInput','Inventory/InventorySlots','Inventory/PlayerInventory','NPC/NpcScheduleMover','Quests/QuestJournal','Time/GameTime','Time/SleepInteractable','Weather/SeasonalVisuals','Weather/WeatherSystem','Weather/WeatherVFX','WorldItems/WorldItemSpawner']
code=['Assets/Scripts/'+p+'.cs' for p in code]
assert not (c/'Temp/UnityLockfile').exists(),'Clone still open'
assert h(r/scene)==(r/'Logs/Step15-ExportGuard.txt').read_text().strip(),'Concurrent source scene edit'
def changes(root):return sorted(p for p,x in b.items() if not (root/p).is_file() or h(root/p)!=x)
assert changes(r)==sorted(code),changes(r)
assert changes(c)==sorted(code+[scene]),changes(c)
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),f'Untested source {p}'
assert not list((c/'Assets').glob('*SmokeProbe*')),'Temporary build probe not removed'
def blocks(p):return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
a,z=blocks(r/'Logs/Step15-GameBefore.unity'),blocks(c/scene);assert a.keys()<=z.keys();new_ids=z.keys()-a.keys();diffs=[];resource_ids=[]
for key,(kind,old) in a.items():
 new=z[key][1]
 if new==old:continue
 if 'FarmLab.GatherableResource' in old:
  m=re.search(r'^  persistentId: (res_[0-9a-f]{12})\n',new,re.M);assert m and new.replace(m[0],'')==old;resource_ids.append(m[1])
 elif key=='1526191045':assert new.replace('Shift+F9: seeds','F9: seeds')==old
 elif key in ['735784080','9223372036854775807']:
  extra=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(extra)==1
  m=re.fullmatch(r'  - \{fileID: (\d+)\}\n',extra[0]);assert m and m[1] in new_ids and new.replace(extra[0],'')==old
 else:raise AssertionError('Unexpected scene block edit '+key)
 diffs.append(dict(id=key,type=kind))
assert len(diffs)==61 and len(resource_ids)==len(set(resource_ids))==58 and len(a)==1185 and len(z)==1196
assets=[p for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
prefixes=['Assets/Scripts/Save/','Assets/Editor/Step15/','Assets/Docs/Step15/'];folders=['Assets/Scripts/Save.meta','Assets/Editor/Step15.meta','Assets/Docs/Step15.meta']
for p in assets:
 rel=p.relative_to(c).as_posix();assert rel in folders or any(rel.startswith(s) for s in prefixes),rel
 dest=r/rel
 if p.suffix=='.meta' and dest.exists():assert re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8'),re.M)[1]==re.search(r'^guid: (.*)$',dest.read_text(encoding='utf-8'),re.M)[1],f'GUID mismatch {rel}'
 if p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),f'Missing meta {p}'
 if dest.exists() and p.suffix!='.meta':assert dest.read_bytes()==p.read_bytes(),f'Unverified source change {rel}'
for name in ['README.md','SAVE_STATE_MAP.md','SAVE_FORMAT.md','VALIDATION.md','PLAYMODE_VALIDATION.md','DELIVERY.md']:
 assert (r/'Assets/Docs/Step15'/name).read_bytes()==(c/'Assets/Docs/Step15'/name).read_bytes()
data=(c/'Assets/Docs/Step15/VALIDATION.md').read_text(encoding='utf-8-sig');play=(c/'Assets/Docs/Step15/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8-sig')
assert data.count('- PASS:')==36 and play.count('- PASS:')==64 and '- FAIL:' not in data+play
for name in ['Step15-Play.log','Step15-Business.log','Step15-Motion.log']:
 text=(r/'Logs'/name).read_text(encoding='utf-8',errors='replace');assert 'STEP15_PLAY_CHECK_COMPLETE failures=0' in text and 'error CS' not in text
for name in ['Step15-WindowsWrite.txt','Step15-WindowsRead.txt']:assert (r/'Logs'/name).read_text().startswith('PASS')
assert 'Succeeded\nerrors=0' in (r/'Logs/Step15-WindowsBuild.txt').read_text()
assert 'return code 0' in (r/'Logs/Step15-DocsImport.log').read_text(encoding='utf-8',errors='replace')
assert (r/'Builds/Step15-Windows/Step15.exe').is_file()
assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step15/README.md').read_text(encoding='utf-8'),re.M))==8
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step15-RootReadmeBefore.md').read_bytes())
screens=list((c/'Assets/Docs/Step15').glob('*Play.png'));assert len(screens)==9 and all(Image.open(p).size==(491,262) for p in screens)
manifest=dict(oldFileChanges=changes(c),originalSceneBlocks=len(a),newSceneBlocks=len(z),changedOldBlocks=diffs,stableResourceIDs=resource_ids,protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),editorAPIPasses=36,playPasses=64,realScreenshots=9,windowsBuild='PASS',windowsWrite='PASS',windowsRead='PASS',exportedFiles=[scene]+[p.relative_to(c).as_posix() for p in assets])
(r/'Logs/Step15-Preflight.json').write_text(json.dumps(manifest,indent=2))
if '--export' in sys.argv:
 for p in assets:
  dest=r/p.relative_to(c);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
 shutil.copy2(c/scene,r/scene);manifest['sceneSHA256']=h(r/scene);(r/'Logs/Step15-Export.json').write_text(json.dumps(manifest,indent=2))
print(json.dumps({k:v for k,v in manifest.items() if k not in ['exportedFiles','changedOldBlocks','stableResourceIDs']},indent=2));print('Export files',len(manifest['exportedFiles']))
