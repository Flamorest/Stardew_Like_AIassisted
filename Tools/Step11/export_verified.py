"""Audit all historical files/scene identities and exact source crops before native Step11 export."""
from pathlib import Path
from PIL import Image
import hashlib,json,re,shutil,sys

root=Path.cwd();copy=root/'.s11';scene='Assets/Scenes/Peninsula_Game.unity'
baseline=json.loads((root/'Logs/Step11-Baseline.json').read_text(encoding='utf-8'))
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
assert digest(root/scene)==(root/'Logs/Step11-ExportGuard.txt').read_text().strip(),'Concurrent source scene edit'
assert not (copy/'Temp/UnityLockfile').exists(),'Owned Unity must exit'
source_changes=[p for p,h in baseline.items() if not (root/p).is_file() or digest(root/p)!=h]
clone_changes=[p for p,h in baseline.items() if not (copy/p).is_file() or digest(copy/p)!=h]
assert source_changes==[],source_changes
assert clone_changes==[scene],clone_changes
for p in (root/'Assets').rglob('*.cs'):assert p.read_bytes()==(copy/p.relative_to(root)).read_bytes(),f'Untested C#: {p}'
def blocks(path):
    t=path.read_text(encoding='utf-8-sig')
    return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',t,re.M|re.S)}
old,new=blocks(root/'Logs/Step11-GameBefore.unity'),blocks(copy/scene);assert old.keys()<=new.keys()
expected={'546892586','836871784','1172741756','1189590551'};diffs=[]
for key,(kind,previous) in old.items():
    after=new[key][1]
    if previous==after:continue
    assert key in expected and kind=='1001',f'Unexpected historical scene change: {key}'
    head,tail=previous.split('    m_AddedComponents:\n');sequence,prefab=tail.split('  m_SourcePrefab:')
    next_head,next_tail=after.split('    m_AddedComponents:\n');next_sequence,next_prefab=next_tail.split('  m_SourcePrefab:')
    assert head==next_head and prefab==next_prefab and next_sequence.startswith(sequence),'Old pose/overrides/components changed'
    added=next_sequence[len(sequence):]
    entries=re.findall(r'    - targetCorrespondingSourceObject: \{fileID: (\d+), guid: ([0-9a-f]+), type: 3\}\n      insertIndex: -1\n      addedObject: \{fileID: (\d+)\}\n',added)
    assert len(entries)==2 and len(added.splitlines())==6
    ids=[e[2] for e in entries];assert all(i not in old for i in ids)
    assert sorted(new[i][0] for i in ids)==['114','50'] and any('FarmLab.NpcScheduleMover' in new[i][1] for i in ids)
    assert all(e[1] in prefab for e in entries),'Added component attached to different prefab'
    diffs.append(dict(id=key,kind=kind,addedComponents=ids))
assert {d['id'] for d in diffs}==expected and len(new)==len(old)+8
rows=json.loads((root/'Assets/Editor/Step11/animation_map.json').read_text(encoding='utf-8'));pixel_checks=0
for row in rows:
    original=root/row['source'];assert digest(original)==row['sourceSHA256'];source=Image.open(original).convert('RGBA')
    for f,(x,y,w,h) in enumerate(row['rectsTopLeft']):
        p=copy/'Assets/Art/NPC/Step11'/row['npc']/f"{row['direction']}_{f}.png";actual=Image.open(p).convert('RGBA')
        assert actual.size==(16,32) and actual.tobytes()==source.crop((x,y,x+w,y+h)).tobytes(),f'Wrong walk crop: {p}'
        pixel_checks+=1
new_assets=[p for p in (copy/'Assets').rglob('*') if p.is_file() and p.relative_to(copy).as_posix() not in baseline]
for p in new_assets:
    rel=p.relative_to(copy)
    if p.suffix=='.meta' and (root/rel).exists():
        guid=lambda f:re.search(r'^guid: (.*)$',f.read_text(encoding='utf-8'),re.M)[1]
        assert guid(p)==guid(root/rel),f'GUID race: {rel}'
    if p.suffix!='.meta':assert p.with_name(p.name+'.meta').is_file(),f'Missing meta: {rel}'
for name in ['README.md','DELIVERY.md','NPC_ANIMATION_MAP.md']:assert (root/'Assets/Docs/Step11'/name).read_bytes()==(copy/'Assets/Docs/Step11'/name).read_bytes()
data=(copy/'Assets/Docs/Step11/VALIDATION.md').read_text(encoding='utf-8');report=(copy/'Assets/Docs/Step11/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
assert '- FAIL:' not in data+report and data.count('- PASS:')==36 and report.count('- PASS:')==48
assert 'Second Play restores original spawn' in report and 'All16 person/direction' in report and '02:00 auto-day' in report
first=(root/'Logs/Step11-FirstPlayReport.md').read_text(encoding='utf-8');assert first.count('- FAIL:')==1
assert 'STEP11_PLAY_CHECK_COMPLETE failures=0' in (root/'Logs/Step11-Followup.log').read_text(encoding='utf-8',errors='replace')
for name in ['Step11-Play.log','Step11-Followup.log','Step11-DocsImport.log']:
    assert 'error CS' not in (root/'Logs'/name).read_text(encoding='utf-8',errors='replace')
manifest=dict(oldFileChanges=clone_changes,oldSceneBlocks=len(old),newSceneBlocks=len(new),changedOldSceneBlocks=diffs,
    preservedOldPNGs=sum(p.endswith('.png') for p in baseline),preservedOldMetas=sum(p.endswith('.meta') for p in baseline),
    editorPasses=36,playPasses=48,walkFramePixelChecks=pixel_checks,exportedFiles=[scene]+[p.relative_to(copy).as_posix() for p in new_assets])
if '--export' in sys.argv:
    for p in new_assets:
        dest=root/p.relative_to(copy);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
    shutil.copy2(copy/scene,root/scene);manifest['sceneSHA256']=digest(root/scene)
    (root/'Logs/Step11-Export.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
else:(root/'Logs/Step11-Preflight.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2))
