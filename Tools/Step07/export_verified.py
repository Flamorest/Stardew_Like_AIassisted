"""Audit the owned Unity verification copy; --export only after successful Play report."""
from pathlib import Path
import hashlib, json, re, shutil, sys

root = Path.cwd()
copy = root / '.s7'
baseline = json.loads((root / 'Logs/Step07-Baseline.json').read_text(encoding='utf-8'))
scene = 'Assets/Scenes/Peninsula_Game.unity'
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()
assert digest(root/scene) == (root/'Logs/Step07-ExportGuard.txt').read_text().strip(), 'Source scene changed during verification'
for path in (root/'Assets').rglob('*.cs'):
    assert path.read_bytes() == (copy/path.relative_to(root)).read_bytes(), f'Untested source: {path}'

changed = [p for p,sha in baseline.items() if not (root/p).is_file() or digest(root/p) != sha]
allowed = {'Assets/Scripts/Inventory/PlayerInventory.cs','Assets/Scripts/Inventory/InventoryUI.cs','Assets/Scripts/Inventory/InventorySlotUI.cs'}
assert set(changed) == allowed, changed
clone_old_changes = [p for p,sha in baseline.items() if not (copy/p).is_file() or digest(copy/p) != sha]
assert set(clone_old_changes) == allowed | {scene}, clone_old_changes

def blocks(path):
    text = path.read_text(encoding='utf-8-sig')
    return {m[2]: (m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)}
old,new = blocks(root/'Logs/Step07-GameBefore.unity'),blocks(copy/scene)
assert old.keys() <= new.keys(), 'Old scene object removed'
diffs=[]
for key,(kind,previous) in old.items():
    after=new[key][1]
    if after==previous:continue
    diffs.append(dict(id=key,kind=kind))
    if kind=='1' and '  m_Name: Step01_InventoryUI\n' in previous:
        strip=lambda t:re.sub(r'  - component: .*\n','',t)
        assert strip(previous)==strip(after),'Canvas root changed beyond added component'
        components=lambda t:re.findall(r'  - component: .*',t)
        assert components(after)[:-1]==components(previous)
    elif kind=='224' and key=='735784080':
        strip=lambda t:re.sub(r'  m_Children:\n(?:  - .*\n)*','  m_Children:\n',t)
        assert strip(previous)==strip(after),'Canvas layout changed'
        children=lambda t:re.search(r'  m_Children:\n((?:  - .*\n)*)',t)[1].splitlines()
        assert children(after)[:-1]==children(previous)
    elif kind=='114' and 'FarmLab.InventoryUI' in previous:
        assert re.sub(r'  storageUI: .*\n','',after)==previous,'InventoryUI wiring changed beyond storage reference'
    elif kind=='1001' and key in ['1367114811','2143773270']:
        original_name='VeryImportantBarrel_ActuallyACrate' if key=='1367114811' else 'Crate'
        new_name='StorageChest_Beach' if key=='1367114811' else 'StorageChest_Farm'
        normalized=after.replace('      value: '+new_name+'\n','      value: '+original_name+'\n')
        normalized=re.sub(r'    m_AddedComponents:\n(?:    - .*\n|      .*\n)*','    m_AddedComponents: []\n',normalized)
        assert normalized==previous,'Chest source/pose/property overrides changed beyond name and added StorageChest'
    else:raise AssertionError(f'Unexpected old block changed {key},type{kind}')
assert len(diffs)==5,diffs

# Old PNGs, all old metas, all historical scenes/prefabs and their property overrides are covered above.
png_count = sum(p.endswith('.png') for p in baseline)
meta_count = sum(p.endswith('.meta') for p in baseline)
new_assets = [p for p in (copy/'Assets').rglob('*') if p.is_file() and p.relative_to(copy).as_posix() not in baseline]
for p in new_assets:
    rel = p.relative_to(copy)
    if p.suffix == '.meta' and (root/rel).exists():
        guid = lambda f: re.search(r'^guid: (.*)$',f.read_text(encoding='utf-8'),re.M)[1]
        assert guid(p) == guid(root/rel), f'New GUID race: {rel}'
report = (copy/'Assets/Docs/Step07/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
assert '- FAIL:' not in report and 'Second Play restores' in report, 'Play acceptance is incomplete'
log = (root/'Logs/Step07-Play.log').read_text(encoding='utf-8',errors='replace')
assert 'STEP07_PLAY_CHECK_COMPLETE failures=0' in log and 'error CS' not in log
manifest = dict(oldFileChanges=clone_old_changes, oldSceneBlocks=len(old), newSceneBlocks=len(new), changedOldSceneBlocks=diffs,
                preservedOldPNGs=png_count,preservedOldMetas=meta_count, playPasses=report.count('- PASS:'),
                editorPasses=(copy/'Assets/Docs/Step07/VALIDATION.md').read_text(encoding='utf-8').count('- PASS:'),
                exportedFiles=[scene]+[p.relative_to(copy).as_posix() for p in new_assets])
if '--export' in sys.argv:
    assert not (copy/'Temp/UnityLockfile').exists(), 'Verification Unity has not shut down cleanly'
    for p in new_assets:
        rel = p.relative_to(copy)
        # README is authored in source after copy creation; leave source text current.
        if rel.as_posix() == 'Assets/Docs/Step07/README.md': continue
        dest = root/rel; dest.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(p,dest)
    shutil.copy2(copy/scene,root/scene)
    manifest['sceneSHA256'] = digest(root/scene)
    (root/'Logs/Step07-Export.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
else:
    (root/'Logs/Step07-Preflight.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2))
