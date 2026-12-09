"""Exact audit of protected originals, native scene deltas, crops, metadata and tested C# before export."""
from pathlib import Path
from PIL import Image
import hashlib,json,re,shutil,sys
r=Path.cwd();c=r/'.s12';scene='Assets/Scenes/Peninsula_Game.unity';settings='ProjectSettings/EditorBuildSettings.asset'
b=json.loads((r/'Logs/Step12-Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Scripts/Camera/PixelCameraFollow.cs','Assets/Scripts/Economy/ShopUI.cs','Assets/Scripts/Player/PlayerMovement2D.cs']
assert not (c/'Temp/UnityLockfile').exists(),'Owned Unity must exit first'
assert h(r/scene)==(r/'Logs/Step12-ExportGuard.txt').read_text().strip(),'Concurrent Game scene edit'
def changes(root):return sorted(p for p,x in b.items() if not (root/p).is_file() or h(root/p)!=x)
assert changes(r)==sorted(code),changes(r)
assert changes(c)==sorted(code+[scene,settings]),changes(c)
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),f'Untested C#: {p}'
# Reverse the three reviewed edits and verify the exact original content hash, including old CRLF.
for p in code:
 s=(r/p).read_text(encoding='utf-8-sig')
 if '/Player/' in p:
  s=s.replace('        public void SetFacing(int facing)\n        {\n            direction = Mathf.Clamp(facing, 0, 3);\n            animator.SetInteger(Direction, direction);\n        }\n\n','')
 elif '/Camera/' in p:
  s=s.replace('            float x = mapBounds.width <= halfWidth * 2 ? mapBounds.center.x :\n                Mathf.Clamp(target.position.x, mapBounds.xMin + halfWidth, mapBounds.xMax - halfWidth);\n            float y = mapBounds.height <= halfHeight * 2 ? mapBounds.center.y :\n                Mathf.Clamp(target.position.y + 1.5f, mapBounds.yMin + halfHeight, mapBounds.yMax - halfHeight);','            float x = Mathf.Clamp(target.position.x, mapBounds.xMin + halfWidth, mapBounds.xMax - halfWidth);\n            float y = Mathf.Clamp(target.position.y + 1.5f, mapBounds.yMin + halfHeight, mapBounds.yMax - halfHeight);')
 else:
  s=s.replace('        public Transform InteractionAnchor { get; private set; }\n','').replace('InteractionAnchor == null || ((Vector2)(inventoryUI.inventory.transform.position - InteractionAnchor.position))','((Vector2)(inventoryUI.inventory.transform.position - Current.transform.position))').replace('Open(ShopStation station, Transform anchor = null)','Open(ShopStation station)').replace('            InteractionAnchor = anchor != null ? anchor : station.transform;\n','').replace('Current = null; InteractionAnchor = null;','Current = null;')
 candidates=[s.encode(),s.replace('\n','\r\n').encode()];assert b[p] in [hashlib.sha256(x).hexdigest() for x in candidates],f'Unexpected runtime edit: {p}'
def blocks(p):return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
a,z=blocks(r/'Logs/Step12-GameBefore.unity'),blocks(c/scene);assert a.keys()<=z.keys();new_ids=z.keys()-a.keys();diffs=[]
for k,(kind,old) in a.items():
 new=z[k][1]
 if new==old:continue
 if k in ['399307497','1292110267']:assert new==old.replace('  m_Enabled: 1\n','  m_Enabled: 0\n')
 elif k=='1170233347':assert new==old.replace("m_Text: 'FARMHOUSE DOOR: E TO SLEEP'","m_Text: 'DOOR: E ENTER | BED: E SLEEP'")
 elif k in ['735784080','9223372036854775807']:
  extra=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(extra)==(1 if k=='735784080' else 4)
  assert all(re.fullmatch(r'  - \{fileID: (\d+)\}\n',x) and re.search(r'fileID: (\d+)',x)[1] in new_ids for x in extra)
  for line in extra:new=new.replace(line,'')
  assert new==old
 else:raise AssertionError('Unexpected old scene block change '+k)
 diffs.append(dict(id=k,type=kind))
assert len(diffs)==5 and len(new_ids)==21
oldsettings=(r/settings).read_text();newsettings=(c/settings).read_text();head,tail=oldsettings.split('  m_configObjects:');nexthead,nexttail=newsettings.split('  m_configObjects:');assert nexthead.startswith(head) and tail==nexttail
addition=nexthead[len(head):];assert len(addition.splitlines())==9
for name in ['Farmhouse_Interior','BeachShop_Interior','BeachFamily_Interior']:
 p=f'Assets/Scenes/Interiors/{name}.unity';guid=re.search(r'^guid: (.*)$',(c/(p+'.meta')).read_text(),re.M)[1];assert f'  - enabled: 1\n    path: {p}\n    guid: {guid}\n' in addition
rows=json.loads((r/'Assets/Editor/Step12/cuts.json').read_text(encoding='utf-8-sig'))
for row in rows:
 assert h(r/row['source'])==row['sourceSHA256'];x,y,w,height=row['rect'];expected=Image.open(r/row['source']).convert('RGBA').crop((x,y,x+w,y+height));actual=Image.open(c/row['file']).convert('RGBA');assert actual.size==expected.size and actual.tobytes()==expected.tobytes()
assets=[p for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
for p in assets:
 dest=r/p.relative_to(c)
 if p.suffix=='.meta' and dest.exists():assert re.search(r'^guid: (.*)$',p.read_text(),re.M)[1]==re.search(r'^guid: (.*)$',dest.read_text(),re.M)[1],f'GUID race: {p}'
 if p.suffix!='.meta':assert p.with_name(p.name+'.meta').is_file(),f'Missing meta: {p}'
for name in ['README.md','DELIVERY.md','INTERIOR_LAYOUT.md','INTERIOR_SPRITE_CUTS.md','VALIDATION.md','PLAYMODE_VALIDATION.md']:
 assert (r/'Assets/Docs/Step12'/name).read_bytes()==(c/'Assets/Docs/Step12'/name).read_bytes()
assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step12/README.md').read_text(encoding='utf-8'),re.M))==8
editor=(c/'Assets/Docs/Step12/VALIDATION.md').read_text(encoding='utf-8-sig');play=(c/'Assets/Docs/Step12/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8-sig');assert editor.count('- PASS:')==52 and play.count('- PASS:')==67 and '- FAIL:' not in editor+play
for name in ['Step12-Play.log','Step12-Night.log']:
 log=(r/'Logs'/name).read_text(encoding='utf-8',errors='replace');assert 'STEP12_PLAY_CHECK_COMPLETE failures=0' in log and 'error CS' not in log
assert 'return code 0' in (r/'Logs/Step12-DocsImport.log').read_text(encoding='utf-8',errors='replace')
manifest=dict(oldFileChanges=changes(c),originalSceneBlocks=len(a),newSceneBlocks=len(z),changedOldBlocks=diffs,protectedPNGCount=sum(p.endswith('.png') for p in b),protectedMetaCount=sum(p.endswith('.meta') for p in b),editorPasses=52,playPasses=67,pixelCropChecks=len(rows),exportedFiles=[scene,settings]+[p.relative_to(c).as_posix() for p in assets])
(r/'Logs/Step12-Preflight.json').write_text(json.dumps(manifest,indent=2))
if '--export' in sys.argv:
 for p in assets:
  dest=r/p.relative_to(c);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
 for p in [scene,settings]:shutil.copy2(c/p,r/p)
 manifest['sceneSHA256']=h(r/scene);(r/'Logs/Step12-Export.json').write_text(json.dumps(manifest,indent=2))
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2));print('Export file count',len(manifest['exportedFiles']))
