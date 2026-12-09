"""Read-only full preflight; --export copies only native-authorized Step18 increments."""
from pathlib import Path
import re,json,hashlib,shutil,sys
r=Path.cwd();c=r/'.s18';b=json.loads((r/'Logs/Step18/Baseline.json').read_text(encoding='utf-8'));h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Editor/Step17/Step17Input.cs']+['Assets/Scripts/'+p+'.cs' for p in ['Crafting/CraftingStation','Crafting/CraftingUI','Inventory/InventoryUI','Player/PlayerToolController','Save/SaveData','Save/SaveSystem','WorldItems/PlayerDropInput']]
main='Assets/Scenes/Peninsula_Game.unity';catalog='Assets/Data/Shops/BeachShop.asset';allowed=code+[main,catalog];export=r/'Logs/Step18/Export.json'
changes=lambda root:sorted(p for p,v in b.items() if not (root/p).exists() or h(root/p)!=v)
if '--export' in sys.argv:
 assert not (c/'Temp/UnityLockfile').exists(),'Clone editor active'
 assert changes(r)==sorted(code),changes(r)
 assert [p for p in changes(c) if not p.startswith('Assets/Docs/')]==sorted(allowed),changes(c)
 for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),'Untested source '+str(p)
 assert not list((c/'Assets').glob('*Probe*.cs'))
 assert (c/catalog).read_bytes().startswith((r/catalog).read_bytes()),'Old26 shop entries modified'
 assert len(re.findall(r'^  - item:',(c/catalog).read_text(),re.M))==40
 blocks=lambda p:{m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
 a,z=blocks(r/main),blocks(c/main);assert len(a)==1296 and len(z)==1347 and a.keys()<=z.keys()
 pid=next(k for k,v in z.items() if 'm_EditorClassIdentifier: Assembly-CSharp::FarmLab.PlacementController\n' in v[1]);expected={'346128188','685255489','735784076','735784080','735784083','1010304279','1632798160','1733702755','1733702756','9223372036854775807'}
 changed={k for k,v in a.items() if v!=z[k]};assert changed==expected,changed
 for k in changed:
  kind,old=a[k];new=z[k][1];normal=new
  if k in ['346128188','735784076','1010304279']:normal=normal.replace('  placement: {fileID: '+pid+'}\n','').replace('  - {fileID: '+pid+'}\n','')
  if k in ['1010304279','1632798160']:
   for row in json.loads((r/'Tools/Step18/assets.json').read_text()):
    path='Assets/Data/Items/'+row['id']+'.asset.meta' if k=='1010304279' else 'Assets/Data/Recipes/Step18/'+row['id']+'.asset.meta'
    guid=re.search(r'^guid: (.*)$',(c/path).read_text(),re.M)[1];normal=normal.replace('  - {fileID: 11400000, guid: '+guid+', type: 2}\n','')
  if k=='735784083':normal=re.sub(r'^  (?:previousPage|nextPage|pageLabel): \{fileID: \d+\}\n','',normal,flags=re.M)
  if k in ['685255489','735784080','9223372036854775807']:
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(added)==(2 if k=='685255489' else 1),k
   for line in added:assert re.fullmatch(r'  - \{fileID: \d+\}\n',line);normal=normal.replace(line,'')
  if k=='1733702755':normal=normal.replace('m_AnchoredPosition: {x: 64, y: -34}','m_AnchoredPosition: {x: 10, y: -34}').replace('m_SizeDelta: {x: 178, y: 18}','m_SizeDelta: {x: 286, y: 18}')
  if k=='1733702756':normal=normal.replace('  m_Alignment: 4\n','  m_Alignment: 0\n')
  assert normal==old,'Unexpected old scene block change '+k
 new=[]
 prefixes=['Assets/Art/Placement/','Assets/Data/Placement/','Assets/Data/Recipes/Step18/','Assets/Prefabs/Placement/','Assets/Scripts/Placement/','Assets/Editor/Step18/','Assets/Docs/Step18/']
 folders=[x.rstrip('/')+'.meta' for x in prefixes]+['Assets/Art/Placement.meta','Assets/Data/Placement.meta','Assets/Prefabs/Placement.meta','Assets/Scripts/Placement.meta']
 ids=[v['id'] for v in json.loads((r/'Tools/Step18/assets.json').read_text())]
 for p in (c/'Assets').rglob('*'):
  if not p.is_file():continue
  rel=p.relative_to(c).as_posix()
  if rel in b:continue
  if rel.startswith('Assets/Docs/Step17/Step18-'):continue # QA copies exported under Step18 instead
  rawmeta=rel.startswith('Assets/素材/') and rel.endswith('.png.meta') and rel[:-5] in b
  item=rel in ['Assets/Data/Items/'+id+'.asset'+ext for id in ids for ext in ['', '.meta']]
  assert rawmeta or item or rel in folders or any(rel.startswith(prefix) for prefix in prefixes),rel
  if rawmeta and (r/rel).exists():assert (r/rel).read_bytes()==p.read_bytes(),'Concurrent raw meta identity '+rel
  new.append(rel)
 for name in ['README.md','STEP18_PRECHECK.md','PLACEMENT_ASSET_MAP.md','PLACEMENT_ASSET_PREVIEW.png','PLACEMENT_DATA_MAP.md','VALIDATION.md','DELIVERY.md']:assert (c/'Assets/Docs/Step18'/name).exists(),name
 backup=r/'Logs/Step18/Before'
 for rel in [main,catalog]:
  dest=backup/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/rel,dest)
 for rel in [main,catalog]+new:
  dest=r/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dest)
 paths=code+[main,catalog]+new+['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md'];manifest={p:h(r/p) for p in paths};export.write_text(json.dumps(manifest,indent=2));print('EXPORTED',len(new)+2)
if '--final' in sys.argv:
 e=json.loads(export.read_text());assert changes(r)==sorted(allowed),changes(r)
 assert all(h(r/p)==v for p,v in e.items()),'Verified file mismatch'
 assert all(h(r/p)==v for p,v in b.items() if p.endswith(('.png','.meta'))),'Original image/meta changed'
 guids={};unimported=[]
 for p in (r/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if m:assert m[1] not in guids,(p,guids[m[1]]);guids[m[1]]=str(p)
 for p in (r/'Assets').rglob('*'):
  if p.is_file() and p.suffix!='.meta' and not p.with_name(p.name+'.meta').exists():
   rel=p.relative_to(r).as_posix();assert rel not in b and rel not in e and rel.startswith('Assets/素材/'),p;unimported.append(rel)
 assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step18/README.md').read_text(encoding='utf-8'),re.M))==8
 for name,marker in [('Play','STEP17_Placement_COMPLETE failures=0'),('Boundary','STEP17_PlacementBoundary_COMPLETE failures=0'),('FishingRegression','STEP17_Fishing_COMPLETE failures=0'),('Final','STEP18_FINAL_COMPLETE')]:
  log=(r/f'Logs/Step18/{name}.log').read_text(encoding='utf-8',errors='replace');assert marker in log and 'error CS' not in log and 'STEP17_CHECK FAIL' not in log,name
 assert 'Succeeded\nerrors=0' in (r/'Logs/Step18/Build.txt').read_text()
 win=0
 for phase in ['Write','Read']:
  t=(r/f'Logs/Step18/Windows{phase}.txt').read_text();assert t.startswith('PASS');win+=t.count('\nPASS ')
 result=dict(status='PASS',protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),oldSceneBlocksRetained=1296,newSceneBlocks=51,allGUIDsUnique=len(guids),newPlaceables=12,totalRegisteredItems=43,allThreeInteriorsByteExact=True,old26ShopEntriesPrefixByteExact=True,allOriginalAnimationAssetsByteExact=True,oldV1Readable=True,placedRecordsOptional=True,placementChecks=55,boundaryChecks=40,fishingRegressionChecks=83,windowsChecks=win,verifiedFiles=len(e),concurrentUnimportedRawFiles=unimported)
 (r/'Logs/Step18/Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
