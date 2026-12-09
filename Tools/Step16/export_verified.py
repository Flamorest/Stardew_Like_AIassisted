"""Read-only full preflight; --export copies only verified Step16 assets and four native scenes."""
from pathlib import Path
import json,hashlib,re,shutil,sys
from PIL import Image
r=Path.cwd();c=r/'.s16';b=json.loads((r/'Logs/Step16-Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Crafting/CraftingStation','Crafting/CraftingUI','Economy/ShopStation','Economy/ShopUI','Farming/FarmField','Gathering/GatherableResource','Interaction/InteractionUI','Interaction/NpcInteractable','Interaction/PlayerInteraction','Inventory/InventoryUI','Inventory/PlayerInventory','Quests/QuestJournal','WorldItems/PlayerDropInput','WorldItems/WorldItem']
code=['Assets/Scripts/'+p+'.cs' for p in code]
main='Assets/Scenes/Peninsula_Game.unity';scenes=[main]+[p.relative_to(r).as_posix() for p in sorted((r/'Assets/Scenes/Interiors').glob('*.unity'))]
changes=lambda root:sorted(p for p,v in b.items() if not (root/p).is_file() or h(root/p)!=v)
assert not (c/'Temp/UnityLockfile').exists(),'Unity clone still active'
assert changes(r)==sorted(code),changes(r)
assert changes(c)==sorted(code+scenes),changes(c)
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),f'Untested source {p}'
assert not list((c/'Assets').glob('*Probe*.cs')),'Temporary Release probe still present'
def blocks(path):return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',path.read_text(encoding='utf-8-sig'),re.M|re.S)}
scene_diffs=[]
slot_guid=re.search(r'^guid: (.*)$',(r/'Assets/Prefabs/UI/Step01/InventorySlot.prefab.meta').read_text(),re.M)[1]
for scene in scenes:
 a,z=blocks(r/scene),blocks(c/scene);assert a.keys()<=z.keys(),f'Old object deleted {scene}'
 diffs=[]
 for key,(kind,old) in a.items():
  new=z[key][1]
  if new==old:continue
  if scene!=main:
   assert kind=='4','Interior old non-root transform changed '+key
   # New child only, all historic poses/components/colliders/renderers byte-exact.
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)]
   assert len(added)==1 and re.fullmatch(r'  - \{fileID: \d+\}\n',added[0]) and new.replace(added[0],'')==old,(scene,key)
  elif kind=='224':pass # existing UI RectTransforms only
  elif kind=='1001':assert slot_guid in old,'Non-UI prefab changed '+key
  elif kind=='114':
   allowed=['UnityEngine.UI.Text','UnityEngine.UI.Button','UnityEngine.UI.Image','UnityEngine.UI.CanvasScaler','UnityEngine.UI.GridLayoutGroup','FarmLab.InventoryUI','FarmLab.InteractionUI','FarmLab.PlayerInteraction']
   if 'FarmLab.StorageUI' in old:assert new.replace('bagPosition: {x: -157, y: 16}','bagPosition: {x: -288, y: 10}')==old,'Unexpected storage config change'
   else:assert any(name in old for name in allowed),'Non-UI original component changed '+key+' '+old
   assert re.search(r'^  m_Script:.*$',old,re.M)[0]==re.search(r'^  m_Script:.*$',new,re.M)[0]
  elif kind=='1':
   if re.search(r'^  m_Name: (EditorHint|SleepHint)$',old,re.M):assert new.replace('  m_IsActive: 0\n','  m_IsActive: 1\n')==old,'Unexpected hint object change'
   else:assert re.search(r'^  m_Name: Step05_UI$',old,re.M),'Unexpected GameObject change '+key
  elif kind=='1660057539':pass # root list adds one Step16 object
  else:raise AssertionError('Unexpected old scene block change '+kind+' '+key)
  diffs.append(dict(id=key,type=kind))
 ids=re.findall(r'^  persistentId: (res_\w+)$',(c/scene).read_text(encoding='utf-8-sig'),re.M)
 if scene==main:assert ids==re.findall(r'^  persistentId: (res_\w+)$',(r/scene).read_text(encoding='utf-8-sig'),re.M) and len(set(ids))==58
 scene_diffs.append(dict(scene=scene,oldBlocks=len(a),nativeBlocks=len(z),changedOld=diffs,newBlocks=len(z)-len(a)))
new=[p for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
prefixes=['Assets/Docs/Step16/','Assets/Editor/Step16/','Assets/Scripts/Polish/','Assets/Audio/Step16/','Assets/Art/Interiors/Step16/']
folders=['Assets/Audio.meta','Assets/Audio/Step16.meta','Assets/Docs/Step16.meta','Assets/Editor/Step16.meta','Assets/Scripts/Polish.meta','Assets/Art/Interiors/Step16.meta']
for p in new:
 rel=p.relative_to(c).as_posix();assert rel in folders or any(rel.startswith(s) for s in prefixes),rel
 if p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),'Missing meta '+rel
for name in ['README.md','STEP16_AUDIT.md','UI_BEFORE_AFTER.md','AUDIO_ASSET_MAP.md','ART_POLISH_NOTES.md','VALIDATION.md','PLAYMODE_VALIDATION.md','DELIVERY.md']:assert (c/'Assets/Docs/Step16'/name).is_file(),name
assert len(re.findall(r'^## [1-8]\.',(c/'Assets/Docs/Step16/README.md').read_text(encoding='utf-8'),re.M))==8
screens=list((c/'Assets/Docs/Step16').glob('*.png'))
for phase in ['Before','After']:
 for width,height in [(491,262),(640,360),(960,540),(1280,720)]:
  photos=list((c/'Assets/Docs/Step16').glob(f'{phase}-{width}x{height}-*.png'));assert len(photos)==(11 if phase=='Before' else 12),(phase,width,len(photos))
  assert all(Image.open(p).size==(width,height) for p in photos)
for name,marker in [('Continuous','STEP16_PLAY_COMPLETE failures=0'),('Boundary','STEP16_BOUNDARY_COMPLETE failures=0')]:
 log=(r/f'Logs/Step16-{name}.log').read_text(encoding='utf-8',errors='replace');assert marker in log and 'error CS' not in log,name
for name in ['WindowsWrite','WindowsRead']:assert (r/f'Logs/Step16-{name}.txt').read_text(encoding='utf-8').startswith('PASS'),name
assert 'Succeeded\nerrors=0' in (r/'Logs/Step16-WindowsBuild.txt').read_text()
assert 'return code 0' in (r/'Logs/Step16-FinalImport.log').read_text(encoding='utf-8',errors='replace')
assert (r/'Builds/Step16-Windows/Step16.exe').is_file() and (r/'Builds/Step15-Windows/Step15.exe').is_file()
validation=(c/'Assets/Docs/Step16/VALIDATION.md').read_text(encoding='utf-8');play=(c/'Assets/Docs/Step16/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
assert '- FAIL:' not in validation+play
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step16-Before/README.md').read_bytes())
manifest=dict(status='PASS',oldCodeChanges=code,sceneDiffs=scene_diffs,protectedOldPNGs=sum(p.endswith('.png') for p in b),protectedOldMetas=sum(p.endswith('.meta') for p in b),stableResourceIDs=58,validationPasses=validation.count('- PASS:'),continuousPasses=play.count('- PASS:'),screenshots=len(screens),exportedFiles=scenes+[p.relative_to(c).as_posix() for p in new])
manifest['verifiedFileHashes']={p:h(c/p) for p in manifest['exportedFiles']+code}
(r/'Logs/Step16-Preflight.json').write_text(json.dumps(manifest,indent=2));print(json.dumps({k:v for k,v in manifest.items() if k not in ['sceneDiffs','exportedFiles','oldCodeChanges','verifiedFileHashes']},indent=2))
if '--export' in sys.argv:
 for rel in manifest['exportedFiles']:
  dest=r/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dest)
 (r/'Logs/Step16-Export.json').write_text(json.dumps(manifest,indent=2));print('EXPORTED',len(manifest['exportedFiles']))
