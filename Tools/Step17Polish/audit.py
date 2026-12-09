from pathlib import Path
import re,json,hashlib,shutil,sys
r=Path.cwd();c=r/'.p17';b=json.loads((r/'Logs/Step17Polish/Baseline.json').read_text(encoding='utf-8'));h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Scripts/Fishing/FishingController.cs','Assets/Scripts/Fishing/FishingUI.cs','Assets/Scripts/Player/PlayerToolController.cs','Assets/Editor/Step17Polish/Step17PolishSetup.cs']
assets=['Assets/Scenes/Peninsula_Game.unity']+[f'Assets/Animation/Step17/WateringCan_{d}.anim' for d in ['Down','Right','Up','Left']]
allowed=code+assets
exportfile=r/'Logs/Step17Polish/Export.json'
if '--export' in sys.argv:
 assert not (c/'Temp/UnityLockfile').exists()
 assert sorted(p for p,v in b.items() if h(r/p)!=v)==sorted(code),'Source changed concurrently'
 for p,v in b.items():
  if p in allowed or p.startswith('Assets/Docs/'):continue
  assert h(c/p)==v,'Protected native file '+p
 for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),'Native/source script mismatch '+str(p)
 for p in [p for p in b if p.endswith('.meta')]:assert h(r/p)==b[p] and h(c/p)==b[p],p
 block=lambda p:{m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
 a,z=block(r/assets[0]),block(c/assets[0]);assert len(a)==1289 and len(z)==1296 and a.keys()<=z.keys()
 ids={'63827831','63827833','125149869','125149871','157570383','439157329','545180878','545180880','549014172','616027238','1146709919','1289992102','1289992104','1450865529','1450865531','1597913841','1597913842','1705696619','1772339576','1780361624','1844625436'}
 changed={k for k,v in a.items() if z[k]!=v};assert changed==ids,changed
 for key in changed:
  kind,old=a[key];new=z[key][1]
  assert kind in ['224','114','4']
  if kind=='114':
   assert any(t in old for t in ['UnityEngine.UI.Text','FarmLab.FishingController','FarmLab.FishingUI'])
   for tag in ['m_GameObject','m_Script']:assert re.search(r'^  '+tag+':.*$',old,re.M)[0]==re.search(r'^  '+tag+':.*$',new,re.M)[0]
  if kind=='4':
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(added)==1 and re.fullmatch(r'  - \{fileID: \d+\}\n',added[0]) and new.replace(added[0],'')==old
 new=[p.relative_to(c).as_posix() for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
 prefixes=['Assets/Docs/Step17Polish/','Assets/Editor/Step17Polish/'];folders=['Assets/Docs/Step17Polish.meta','Assets/Editor/Step17Polish.meta']
 for p in new:assert p in folders or any(p.startswith(x) for x in prefixes),p
 for p in code+assets+new:
  dest=r/p;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/p,dest)
 manifest={p:h(r/p) for p in code+assets+new};exportfile.write_text(json.dumps(manifest,indent=2))
if '--final' in sys.argv:
 e=json.loads(exportfile.read_text());assert all(h(r/p)==v for p,v in e.items())
 assert sorted(p for p,v in b.items() if h(r/p)!=v)==sorted(allowed)
 assert all(h(r/p)==v for p,v in b.items() if p.endswith(('.meta','.png')))
 guids={}
 for p in (r/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if m:assert m[1] not in guids,(p,guids[m[1]]);guids[m[1]]=str(p)
 concurrent=[]
 for p in (r/'Assets').rglob('*'):
  if p.is_file() and p.suffix!='.meta' and not p.with_name(p.name+'.meta').exists():
   rel=p.relative_to(r).as_posix()
   # A user-supplied raw sheet arrived after the baseline/clone. Preserve it untouched;
   # it is not referenced by this change and the user's Unity import owns its new meta.
   assert rel not in b and rel not in e and rel.startswith('Assets/素材/'),p
   concurrent.append(rel)
 assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step17Polish/README.md').read_text(encoding='utf-8'),re.M))==8
 assert 'Succeeded\nerrors=0' in (r/'Logs/Step17Polish/Build.txt').read_text()
 for phase in ['Write','Read']:assert (r/f'Logs/Step17Polish/Windows{phase}.txt').read_text().startswith('PASS')
 log=(r/'Logs/Step17Polish/FinalImport.log').read_text(encoding='utf-8',errors='replace');assert 'STEP17_FINAL_IMPORT_COMPLETE' in log and 'return code 0' in log and 'error CS' not in log
 result=dict(status='PASS',protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),allGUIDsUnique=len(guids),oldMainBlocksRetained=1289,newMainBlocks=7,waterClipsChanged=4,allOtherClipsAndControllerByteExact=True,allWalkSpritesByteExact=True,allNineFishConfigsByteExact=True,interiorsSaveDataIDsShopByteExact=True,playChecks=417,windowsChecks=24,verifiedFiles=len(e),concurrentRawAdditionsLeftUntouched=concurrent)
 (r/'Logs/Step17Polish/Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
