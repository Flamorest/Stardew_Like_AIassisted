"""Protect original assets; export ONLY native Step19 scene/meta additions after verification."""
from pathlib import Path
import re,json,hashlib,shutil,difflib,sys
r=Path.cwd();c=r/'.s19';out=r/'Logs/Step19';b=json.loads((out/'Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
oldcode=['Assets/Scripts/'+p+'.cs' for p in ['NPC/NpcGridPath','NPC/NpcScheduleMover','NPC/NpcDialogueUI','Placement/PlacementController','Gathering/GatherableResource','Save/SaveSystem']]
main='Assets/Scenes/Peninsula_Game.unity';allowed=oldcode+[main]
changes=lambda root:sorted(p for p,v in b.items() if not (root/p).exists() or h(root/p)!=v)
def blocks(p):return {m[2]:m[0] for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
manifest=out/'Export.json'
if '--export' in sys.argv:
 assert not (c/'Temp/UnityLockfile').exists(),'Clone Unity active'
 assert changes(r)==sorted(oldcode),changes(r)
 assert [p for p in changes(c) if not p.startswith('Assets/Docs/')]==sorted(allowed),changes(c)
 for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),'Source != tested '+str(p)
 assert not list((c/'Assets').glob('*Probe*.cs'))
 a,z=blocks(r/main),blocks(c/main);assert len(a)==1347 and a.keys()<=z.keys()
 additions=[z[k] for k in z.keys()-a.keys()];assert len(additions)==4 and sum(' stripped\nCapsuleCollider2D:' in v for v in additions)==1
 altered=[k for k in a if a[k]!=z[k]];assert len(altered)==5,altered
 mover=0
 for k in altered:
  old,new=a[k],z[k]
  if 'FarmLab.NpcScheduleMover' in old:
   mover+=1
   normal=re.sub(r'^  (?:navigation|waypointTolerance|targetTolerance|maxGoalSearchRadius|repathCooldown):.*\n','',new,flags=re.M)
   assert normal==old,'Unexpected NPC configuration edits '+k
  else:
   assert '!u!1660057539' in old,'Unexpected old block '+k
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(added)==1 and re.fullmatch(r'  - \{fileID: \d+\}\n',added[0])
   assert new.replace(added[0],'')==old
 assert mover==4
 prefixes=['Assets/Editor/Step19/','Assets/Docs/Step19/'];specific=['Assets/Editor/Step19.meta','Assets/Docs/Step19.meta','Assets/Scripts/NPC/GridPathfinder.cs','Assets/Scripts/NPC/GridPathfinder.cs.meta']
 new=[]
 for p in (c/'Assets').rglob('*'):
  if not p.is_file():continue
  rel=p.relative_to(c).as_posix()
  if rel in b:continue
  if rel.startswith(('Assets/Docs/Step17/','Assets/Docs/Step18/')):continue # regression screenshots/reports remain QA-only
  assert rel in specific or any(rel.startswith(prefix) for prefix in prefixes),rel
  new.append(rel)
 backup=out/'Before'
 for rel in [main]:
  dest=backup/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/rel,dest)
 for rel in ['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md']:
  (backup/rel).parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,backup/rel)
 (out/'Scene.diff').write_text(''.join(difflib.unified_diff((r/main).read_text(encoding='utf-8-sig').splitlines(True),(c/main).read_text(encoding='utf-8-sig').splitlines(True),fromfile='Step18',tofile='Step19')),encoding='utf-8')
 for rel in [main]+new:
  dest=r/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dest)
 paths=oldcode+[main]+new+['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md']
 manifest.write_text(json.dumps({p:h(r/p) for p in paths},indent=2));print('EXPORTED',len(new)+1,'native files')
if '--final' in sys.argv:
 e=json.loads(manifest.read_text());assert changes(r)==sorted(allowed),changes(r)
 assert all(h(r/p)==v for p,v in e.items()),'Verified file mismatch'
 assert all(h(r/p)==v for p,v in b.items() if p.endswith(('.png','.meta'))),'Original image/meta changed'
 assert all(h(r/p)==v for p,v in b.items() if p.startswith('Assets/Scenes/Interiors/') or '/Animations/' in p or p.startswith('Assets/Data/NPC/') or p.startswith('Assets/Prefabs/Characters/'))
 assert h(r/'Assets/Scripts/Save/SaveData.cs')==b['Assets/Scripts/Save/SaveData.cs']
 guids={}
 for p in (r/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if m:assert m[1] not in guids,(p,guids[m[1]]);guids[m[1]]=str(p)
 unimported={}
 for p in (r/'Assets').rglob('*'):
  if p.is_file() and p.suffix!='.meta' and not p.with_name(p.name+'.meta').exists():
   rel=p.relative_to(r).as_posix();assert rel not in b and rel not in e and rel.startswith('Assets/素材/') and p.suffix=='.png',str(p)
   unimported[rel]=h(p) # Concurrent user raw art stays untouched/unimported, outside this step.
 for name,marker in [('API','STEP19_API_COMPLETE checks=40'),('Play','STEP19_AI_COMPLETE failures=0'),('Boundary','STEP19_AIBoundary_COMPLETE failures=0'),('PlacementRegression','STEP17_PlacementBoundary_COMPLETE failures=0'),('FishingRegression','STEP17_Fishing_COMPLETE failures=0'),('Final','STEP19_FINAL_COMPLETE')]:
  log=(out/(name+'.log')).read_text(encoding='utf-8',errors='replace');assert marker in log and 'error CS' not in log and 'CHECK FAIL' not in log and 'MissingReferenceException:' not in log,name
 assert 'Succeeded\nerrors=0' in (out/'Build.txt').read_text()
 for phase in ['Write','Read']:assert (out/f'Windows{phase}.txt').read_text().startswith('PASS'),phase
 assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step19/README.md').read_text(encoding='utf-8'),re.M))==8
 counts=json.loads((out/'Counts.json').read_text())
 result=dict(status='PASS',protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),oldSceneBlocksRetained=1347,newSceneBlocks=len(blocks(r/main))-1347,oldNPCsRetained=4,oldNPCBlocksModifiedOnlyNavigationReferencesAndParameters=4,allThreeInteriorsByteExact=True,originalAnimationAndCharacterAssetsByteExact=True,saveDataV1ByteExact=True,allGUIDsUnique=len(guids),verifiedFiles=len(e),checks=counts,concurrentUnimportedRawFiles=unimported)
 (out/'Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
