"""Read-only baseline and native-object audit; --export copies only checked increments."""
from pathlib import Path
import json,hashlib,re,shutil,sys
from PIL import Image
r=Path.cwd();c=r/'.s17';b=json.loads((r/'Logs/Step17-Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Scripts/'+p+'.cs' for p in ['Inventory/InventoryUI','Items/ItemDefinition','Player/PlayerToolController','Polish/GameAudio','Save/SaveSystem']]
main='Assets/Scenes/Peninsula_Game.unity';shop='Assets/Data/Shops/BeachShop.asset'
changes=lambda root:sorted(p for p,v in b.items() if not (root/p).is_file() or h(root/p)!=v)
assert not (c/'Temp/UnityLockfile').exists(),'Clone is active'
assert changes(r)==sorted(code),changes(r)
assert changes(c)==sorted(code+[main,shop]),changes(c)
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),f'Untested source {p}'
assert not list((c/'Assets').glob('*Probe*.cs'))
assert (c/shop).read_bytes().startswith((r/shop).read_bytes()),'Old shop changed'
assert len(re.findall(r'^  - item:',(c/shop).read_text(),re.M))==26
blocks=lambda p:{m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
a,z=blocks(r/main),blocks(c/main);assert a.keys()<=z.keys();assert len(a)==1214 and len(z)==1289
expected={'120769373','120769379','346128188','735784076','735784080','1010304279','1034935133','9223372036854775807'}
diffs=[]
for key,(kind,old) in a.items():
 new=z[key][1]
 if new==old:continue
 assert key in expected,(key,kind)
 normalized=new
 if key=='120769373':
  normalized=normalized.replace('0cd192b6813ba7b4689c5279a04d4601','18879a0cf0f6b5a4d8a517bcd2ccd387').replace('13e5190b82d593944807764e1eca1147','461ebb849463b2146913cc30a3834bb1')
  normalized=normalized.replace('    - targetCorrespondingSourceObject: {fileID: 8511585347156140306, guid: 7f9e09117c4495e479b612dda9b8a7f6, type: 3}\n      insertIndex: -1\n      addedObject: {fileID: 157570383}\n','')
 elif key=='735784080':normalized=normalized.replace('  - {fileID: 1146709920}\n','')
 elif kind=='1660057539':normalized=normalized.replace('  - {fileID: 1758685383}\n','').replace('  - {fileID: 1705696619}\n','')
 else:
  normalized=normalized.replace('  fishing: {fileID: 157570383}\n','').replace('  - {fileID: 157570383}\n','')
  if key=='1010304279':
   ids=['fish_sea_blue','fish_sea_silver','fish_sea_gold','fish_sea_orange','fish_sea_red','fish_sea_purple','fish_fresh_brown','fish_fresh_green','fish_fresh_jade','fishing_rod']
   for item in ids:
    guid=re.search(r'^guid: (.*)$',(c/f'Assets/Data/Items/{item}.asset.meta').read_text(),re.M)[1]
    normalized=normalized.replace(f'  - {{fileID: 11400000, guid: {guid}, type: 2}}\n','')
 assert normalized==old,'Unexpected native old block change '+key
 diffs.append(dict(id=key,type=kind))
assert {v['id'] for v in diffs}==expected
ids=lambda text:re.findall(r'^  persistentId: (res_\w+)$',text,re.M)
assert ids((r/main).read_text())==ids((c/main).read_text()) and len(set(ids((c/main).read_text())))==58
new=[p.relative_to(c).as_posix() for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
prefixes=['Assets/Art/Characters/Step17/','Assets/Art/Fishing/Step17/','Assets/Animation/Step17/','Assets/Data/Fishing/','Assets/Scripts/Fishing/','Assets/Editor/Step17/','Assets/Docs/Step17/']
folders=['Assets/Art/Characters/Step17.meta','Assets/Art/Fishing.meta','Assets/Art/Fishing/Step17.meta','Assets/Animation/Step17.meta','Assets/Data/Fishing.meta','Assets/Scripts/Fishing.meta','Assets/Editor/Step17.meta','Assets/Docs/Step17.meta']
for name in new:
 allowed=name in folders or any(name.startswith(p) for p in prefixes) or re.fullmatch(r'Assets/Data/Items/(fish_(sea|fresh)_\w+|fishing_rod)\.asset(\.meta)?',name)
 raw_meta=name.startswith('Assets/素材/') and name.endswith('.png.meta') and name[:-5] in b
 assert allowed or raw_meta,name
 if not name.endswith('.meta'):assert (c/(name+'.meta')).exists(),'Missing meta '+name
 if (r/name).exists() and name.endswith('.meta'):assert (r/name).read_bytes()==(c/name).read_bytes(),'Source new meta identity differs '+name
doc=c/'Assets/Docs/Step17'
for name in ['README.md','STEP17_AUDIT.md','ANIMATION_MAP_STEP17.md','FISH_ASSET_MAP.md','VALIDATION.md','PLAYMODE_VALIDATION.md','DELIVERY.md']:assert (doc/name).is_file()
assert len(re.findall(r'^## [1-8]\.',(doc/'README.md').read_text(encoding='utf-8'),re.M))==8
validation=(doc/'VALIDATION.md').read_text(encoding='utf-8');play=(doc/'PLAYMODE_VALIDATION.md').read_text(encoding='utf-8');assert '- FAIL:' not in validation+play
assert validation.count('- PASS:')==160 and play.count('- PASS:')==123
for size in [(491,262),(640,360),(960,540)]:assert Image.open(doc/f'Minigame-{size[0]}x{size[1]}.png').size==size
for name,marker in [('CheckpointA','STEP17_A_COMPLETE failures=0'),('Configuration','STEP17_CONFIGURATION_COMPLETE failures=0'),('FishingPlay','STEP17_Fishing_COMPLETE failures=0'),('ExtraPlay','STEP17_Extra_COMPLETE failures=0'),('FinalImport','STEP17_FINAL_IMPORT_COMPLETE')]:
 log=(r/f'Logs/Step17-{name}.log').read_text(encoding='utf-8',errors='replace');assert marker in log and 'error CS' not in log,name
assert 'return code 0' in (r/'Logs/Step17-FinalImport.log').read_text(encoding='utf-8',errors='replace')
for name in ['Write','Read']:assert (r/f'Logs/Step17-Windows{name}.txt').read_text().startswith('PASS')
assert 'Succeeded\nerrors=0' in (r/'Logs/Step17-WindowsBuild.txt').read_text()
assert (r/'Builds/Step17-Windows/Step17.exe').is_file() and (r/'Builds/Step16-Windows/Step16.exe').is_file()
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step17-Before/README.md').read_bytes())
e=dict(status='PASS',oldCodeChanges=code,nativeChanges=[main,shop],mainScene=dict(oldBlocks=len(a),nativeBlocks=len(z),changedOld=diffs,newBlocks=len(z)-len(a)),protectedOldPNGs=sum(p.endswith('.png') for p in b),protectedOldMetas=sum(p.endswith('.meta') for p in b),protectedBaselineFiles=len(b),stableResourceIDs=58,validationPasses=160,playPasses=123,releasePasses=sum((r/f'Logs/Step17-Windows{phase}.txt').read_text().count('\nPASS ') for phase in ['Write','Read']),screenshots=len(list(doc.glob('*.png'))),exportedFiles=[main,shop]+new)
e['verifiedFileHashes']={p:h(c/p) for p in e['exportedFiles']+code}
(r/'Logs/Step17-Preflight.json').write_text(json.dumps(e,indent=2));print(json.dumps({k:v for k,v in e.items() if k not in ['mainScene','exportedFiles','oldCodeChanges','verifiedFileHashes']},indent=2))
if '--export' in sys.argv:
 for rel in e['exportedFiles']:
  dest=r/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dest)
 (r/'Logs/Step17-Export.json').write_text(json.dumps(e,indent=2));print('EXPORTED',len(e['exportedFiles']))
