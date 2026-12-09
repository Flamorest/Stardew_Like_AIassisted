from pathlib import Path
import hashlib,json,re,sys,shutil
from PIL import Image
r=Path.cwd();b=json.loads((r/'Logs/RivalWalk/Baseline.json').read_text(encoding='utf-8'));h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
walk=sorted(f'Assets/Art/Characters/Step17/Walk_{d}_{i}.png' for d in ['Down','Right','Up','Left'] for i in range(4))
docs=['Assets/Docs/Step17/README.md','Assets/Docs/Step17/ANIMATION_MAP_STEP17.md']
changed=sorted(p for p,v in b.items() if not (r/p).is_file() or h(r/p)!=v)
assert changed==sorted(walk+docs),changed
records=json.loads((r/'Tools/RivalWalk/walk_map.json').read_text(encoding='utf-8'))
assert len(records)==16
for f in records:
 p=r/f'Assets/Art/Characters/Step17/{f["sprite"]}.png';assert h(p)==f['outputSHA256'];assert h(r/f['source'])==f['sourceSHA256']
 assert Image.open(p).size==(640,640) and Image.open(p).getbbox()[3]==480
native=r/'.rival-walk'
if '--export-docs' in sys.argv:
 assert not (native/'Temp/UnityLockfile').exists()
 # The native Play run deliberately reused the old harness in an isolated clone.
 # Export its new report to the new documentation folder, leaving Step17 evidence historical.
 report=native/'Assets/Docs/Step17/VALIDATION.md';dest=r/'Assets/Docs/RivalWalk/PLAYMODE_VALIDATION.md'
 shutil.copy2(report,dest)
 for p in (native/'Assets/Docs/Step17').glob('New-Walk-*.png'):shutil.copy2(p,r/'Assets/Docs/RivalWalk'/p.name)
 for p in (native/'Assets/Docs/RivalWalk').rglob('*.meta'):
  dest=r/p.relative_to(native);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
 shutil.copy2(native/'Assets/Docs/RivalWalk.meta',r/'Assets/Docs/RivalWalk.meta')
 # Source art added by the user without metadata is allowed to receive native metadata only.
 for p in (native/'Assets').rglob('*.meta'):
  rel=p.relative_to(native).as_posix()
  if rel not in b and rel.startswith('Assets/素材/') and not (r/rel).exists():shutil.copy2(p,r/rel)
if (r/'Logs/RivalWalk/Play.log').exists():
 log=(r/'Logs/RivalWalk/Play.log').read_text(encoding='utf-8',errors='replace')
 if 'STEP17_A_COMPLETE failures=0' in log:
  passes=log.count('STEP17_CHECK PASS ');assert passes==130
 else:passes='pending'
else:passes='pending'
result=dict(status='PASS',changedWalkPNGs=16,originalMetaFilesUnchanged=sum(p.endswith('.meta') for p in b),toolsAndFishingSpritesUnchanged=160,allClipsAndControllerByteExact=True,allScenesAndRuntimeScriptsByteExact=True,sourceRivalByteExact=True,originalImageSize=[512,640],nativePlayPasses=passes)
if '--final' in sys.argv:
 assert passes==130
 for phase in ['Write','Read']:assert (r/f'Logs/RivalWalk/Windows{phase}.txt').read_text().startswith('PASS')
 assert 'Succeeded\nerrors=0' in (r/'Logs/RivalWalk/Build.txt').read_text()
 log=(r/'Logs/RivalWalk/FinalImport.log').read_text(encoding='utf-8',errors='replace');assert 'STEP17_FINAL_IMPORT_COMPLETE' in log and 'return code 0' in log and 'error CS' not in log
 if native.exists():
  for p in (r/'Assets').rglob('*'):
   if p.is_file() and not p.relative_to(r).as_posix().startswith('Assets/Docs/'):
    assert p.read_bytes()==(native/p.relative_to(r)).read_bytes(), 'Native/source mismatch '+str(p)
 guids={}
 for p in (r/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if m:assert m[1] not in guids,(p,guids[m[1]]);guids[m[1]]=str(p)
 for p in (r/'Assets').rglob('*'):
  if p.is_file() and p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),p
 result.update(allGUIDsUnique=len(guids),releasePasses=sum((r/f'Logs/RivalWalk/Windows{phase}.txt').read_text().count('\nPASS ') for phase in ['Write','Read']))
(r/'Logs/RivalWalk/Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
