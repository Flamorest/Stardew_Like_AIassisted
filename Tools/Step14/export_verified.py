"""Preflight every protected file and native scene delta before exporting any Unity asset."""
from pathlib import Path
from PIL import Image
import json,hashlib,re,shutil,sys
r=Path.cwd();c=r/'.s14';scene='Assets/Scenes/Peninsula_Game.unity';b=json.loads((r/'Logs/Step14-Baseline.json').read_text())
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Scripts/Farming/FarmField.cs','Assets/Scripts/NPC/NpcScheduleMover.cs']
assert not (c/'Temp/UnityLockfile').exists(),'Native clone still open'
assert h(r/scene)==(r/'Logs/Step14-ExportGuard.txt').read_text().strip(),'Concurrent original scene edit'
def changes(root):return sorted(p for p,x in b.items() if not (root/p).is_file() or h(root/p)!=x)
assert changes(r)==sorted(code),changes(r)
assert changes(c)==sorted(code+[scene]),changes(c)
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),f'Untested code {p}'
def blocks(p):return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
a,z=blocks(r/'Logs/Step14-GameBefore.unity'),blocks(c/scene);assert a.keys()<=z.keys();new_ids=z.keys()-a.keys();diffs=[]
for key,(kind,old) in a.items():
 new=z[key][1]
 if old==new:continue
 if key=='142860190':
  extra=re.search(r'^  weather: \{fileID: (\d+)\}\n',new,re.M);assert extra and extra[1] in new_ids and 'FarmLab.WeatherSystem' in z[extra[1]][1]
  assert new.replace(extra[0],'')==old
 elif key in ['546892590','836871788','1172741760','1189590555']:
  extra=re.search(r'^  weather: \{fileID: (\d+)\}\n  shelter:\n    targetCell: \{x: (\d+), y: 25, z: 0\}\n    idleFacing: 2\n',new,re.M)
  assert extra and extra[1] in new_ids and extra[2]=={'546892590':'56','836871788':'60','1172741760':'62','1189590555':'54'}[key]
  assert new.replace(extra[0],'')==old
 elif key in ['1286275202','9223372036854775807']:
  extra=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(extra)==1
  m=re.fullmatch(r'  - \{fileID: (\d+)\}\n',extra[0]);assert m and m[1] in new_ids and new.replace(extra[0],'')==old
 else:raise AssertionError('Unexpected old scene block edit '+key)
 diffs.append(dict(id=key,type=kind))
assert len(diffs)==7 and len(a)==1117 and len(z)==1185
assets=[p for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
prefixes=['Assets/Art/Seasons/Step14/','Assets/Scripts/Weather/','Assets/Editor/Step14/','Assets/Docs/Step14/']
folders=['Assets/Art/Seasons.meta','Assets/Art/Seasons/Step14.meta','Assets/Scripts/Weather.meta','Assets/Editor/Step14.meta','Assets/Docs/Step14.meta']
for p in assets:
 rel=p.relative_to(c).as_posix();assert rel in folders or any(rel.startswith(s) for s in prefixes),rel
 dest=r/rel
 if p.suffix=='.meta' and dest.exists():assert re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8'),re.M)[1]==re.search(r'^guid: (.*)$',dest.read_text(encoding='utf-8'),re.M)[1],f'GUID mismatch {rel}'
 if p.suffix!='.meta':assert p.with_name(p.name+'.meta').is_file(),f'Missing meta {p}'
 if dest.exists() and p.suffix!='.meta':assert dest.read_bytes()==p.read_bytes(),f'Unverified source change {rel}'
cuts=json.loads((r/'Assets/Editor/Step14/cuts.json').read_text(encoding='utf-8'))['rows'];assert len(cuts)==19
for row in cuts:
 for v in row['variants']:
  src=r/v['source'];assert h(src)==v['sourceSHA256'];x,y,w,hh=v['rect'];expected=Image.open(src).convert('RGBA').crop((x,y,x+w,y+hh))
  for root in [r,c]:
   got=Image.open(root/v['file']).convert('RGBA');assert expected.size==got.size and expected.tobytes()==got.tobytes(),v['file']
docs=['README.md','SEASONAL_ASSET_MAP.md','WEATHER_RULES.md','VALIDATION.md','PLAYMODE_VALIDATION.md','DELIVERY.md']
for name in docs:assert (r/'Assets/Docs/Step14'/name).read_bytes()==(c/'Assets/Docs/Step14'/name).read_bytes()
data=(c/'Assets/Docs/Step14/VALIDATION.md').read_text(encoding='utf-8-sig');play=(c/'Assets/Docs/Step14/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8-sig')
assert data.count('- PASS:')==61 and play.count('- PASS:')==52 and '- FAIL:' not in data+play
for name in ['Step14-Play.log','Step14-SnowFollowup.log']:
 text=(r/'Logs'/name).read_text(encoding='utf-8',errors='replace');assert 'STEP14_PLAY_CHECK_COMPLETE failures=0' in text and 'error CS' not in text
assert 'return code 0' in (r/'Logs/Step14-DocsImport.log').read_text(encoding='utf-8',errors='replace')
assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step14/README.md').read_text(encoding='utf-8'),re.M))==8
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step14-RootReadmeBefore.md').read_bytes())
screens=list((c/'Assets/Docs/Step14').glob('*_Play.png'));assert len(screens)==15 and all(Image.open(p).size==(491,262) for p in screens)
manifest=dict(oldFileChanges=changes(c),originalSceneBlocks=len(a),newSceneBlocks=len(z),changedOldBlocks=diffs,protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),exactDerivedSprites=76,newTiles=44,editorAPIPasses=61,playPasses=52,realScreenshots=15,exportedFiles=[scene]+[p.relative_to(c).as_posix() for p in assets])
(r/'Logs/Step14-Preflight.json').write_text(json.dumps(manifest,indent=2))
if '--export' in sys.argv:
 for p in assets:
  dest=r/p.relative_to(c);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
 shutil.copy2(c/scene,r/scene);manifest['sceneSHA256']=h(r/scene);(r/'Logs/Step14-Export.json').write_text(json.dumps(manifest,indent=2))
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2));print('Export files',len(manifest['exportedFiles']))
