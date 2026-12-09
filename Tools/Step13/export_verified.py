"""Verify protected assets, exact additive scene edits and tested code before copying native Step13 assets."""
from pathlib import Path
import json,hashlib,re,shutil,sys
r=Path.cwd();c=r/'.s13';scene='Assets/Scenes/Peninsula_Game.unity';b=json.loads((r/'Logs/Step13-Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Scripts/Interaction/NpcInteractable.cs','Assets/Scripts/Inventory/InventoryUI.cs','Assets/Scripts/NPC/NpcDialogueUI.cs','Assets/Scripts/Player/PlayerToolController.cs','Assets/Scripts/WorldItems/PlayerDropInput.cs']
assert not (c/'Temp/UnityLockfile').exists();assert h(r/scene)==(r/'Logs/Step13-ExportGuard.txt').read_text().strip(),'Concurrent source scene edit'
def changes(root):return sorted(p for p,x in b.items() if not (root/p).is_file() or h(root/p)!=x)
assert changes(r)==sorted(code),changes(r);assert changes(c)==sorted(code+[scene]),changes(c)
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),f'Untested code {p}'
def blocks(p):return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
a,z=blocks(r/'Logs/Step13-GameBefore.unity'),blocks(c/scene);assert a.keys()<=z.keys();new_ids=z.keys()-a.keys();diffs=[]
for key,(kind,old) in a.items():
 new=z[key][1]
 if new==old:continue
 if key=='120769373':
  head,tail=old.split('    m_AddedComponents:\n');seq,prefab=tail.split('  m_SourcePrefab:');nh,nt=new.split('    m_AddedComponents:\n');ns,np=nt.split('  m_SourcePrefab:');assert head==nh and prefab==np and ns.startswith(seq)
  extra=ns[len(seq):];m=re.fullmatch(r'    - targetCorrespondingSourceObject: \{fileID: 8511585347156140306, guid: 7f9e09117c4495e479b612dda9b8a7f6, type: 3\}\n      insertIndex: -1\n      addedObject: \{fileID: (\d+)\}\n',extra);assert m and m[1] in new_ids and 'FarmLab.QuestJournal' in z[m[1]][1]
 elif key in ['735784074','735784080','2015029628','9223372036854775807']:
  extra=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(extra)==1
  m=re.fullmatch(r'  - (?:component: )?\{fileID: (\d+)\}\n',extra[0]);assert m and m[1] in new_ids
  assert new.replace(extra[0],'')==old
 elif key in ['735784076','735784085']:
  assert new.startswith(old);extra=new[len(old):];names=['questUI'] if key=='735784076' else ['quests','questPanel','questButton','questLabel','questProgress'];matches=re.findall(r'  (\w+): \{fileID: (\d+)\}\n',extra)
  assert [m[0] for m in matches]==names and all(m[1] in new_ids for m in matches) and len(matches)==len(extra.splitlines())
 else:raise AssertionError('Unexpected old scene block edit '+key)
 diffs.append(dict(id=key,type=kind))
assert len(diffs)==7 and len(a)==1057 and len(z)==1117
assets=[p for p in (c/'Assets').rglob('*') if p.is_file() and p.relative_to(c).as_posix() not in b]
for p in assets:
 dest=r/p.relative_to(c)
 if p.suffix=='.meta' and dest.exists():assert re.search(r'^guid: (.*)$',p.read_text(),re.M)[1]==re.search(r'^guid: (.*)$',dest.read_text(),re.M)[1],f'GUID mismatch {p}'
 if p.suffix!='.meta':assert p.with_name(p.name+'.meta').is_file(),f'Missing meta {p}'
for name in ['README.md','DELIVERY.md','QUEST_ASSET_MAP.md','VALIDATION.md','PLAYMODE_VALIDATION.md']:assert (r/'Assets/Docs/Step13'/name).read_bytes()==(c/'Assets/Docs/Step13'/name).read_bytes()
data=(c/'Assets/Docs/Step13/VALIDATION.md').read_text(encoding='utf-8-sig');play=(c/'Assets/Docs/Step13/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8-sig');assert data.count('- PASS:')==41 and play.count('- PASS:')==59 and '- FAIL:' not in data+play
for name in ['Step13-Play.log','Step13-Api.log']:
 text=(r/'Logs'/name).read_text(encoding='utf-8',errors='replace');assert 'STEP13_PLAY_CHECK_COMPLETE failures=0' in text and 'error CS' not in text
assert 'return code 0' in (r/'Logs/Step13-DocsImport.log').read_text(encoding='utf-8',errors='replace')
assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step13/README.md').read_text(encoding='utf-8'),re.M))==8
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step13-RootReadmeBefore.md').read_bytes())
manifest=dict(oldFileChanges=changes(c),originalSceneBlocks=len(a),newSceneBlocks=len(z),changedOldBlocks=diffs,protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),editorAPIPasses=41,playPasses=59,exportedFiles=[scene]+[p.relative_to(c).as_posix() for p in assets])
(r/'Logs/Step13-Preflight.json').write_text(json.dumps(manifest,indent=2))
if '--export' in sys.argv:
 for p in assets:
  dest=r/p.relative_to(c);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
 shutil.copy2(c/scene,r/scene);manifest['sceneSHA256']=h(r/scene);(r/'Logs/Step13-Export.json').write_text(json.dumps(manifest,indent=2))
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2));print('Export files',len(manifest['exportedFiles']))
