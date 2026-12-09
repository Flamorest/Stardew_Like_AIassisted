"""Audit the owned Unity verification copy; --export only after successful Play report."""
from pathlib import Path
import hashlib, json, re, shutil, sys

root = Path.cwd()
copy = root / '.s6'
baseline = json.loads((root / 'Logs/Step06-Baseline.json').read_text(encoding='utf-8'))
scene = 'Assets/Scenes/Peninsula_Game.unity'
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()
assert digest(root/scene) == (root/'Logs/Step06-ExportGuard.txt').read_text().strip(), 'Source scene changed during verification'
for path in (root/'Assets').rglob('*.cs'):
    assert path.read_bytes() == (copy/path.relative_to(root)).read_bytes(), f'Untested source: {path}'

changed = [p for p,sha in baseline.items() if not (root/p).is_file() or digest(root/p) != sha]
assert set(changed) == {'Assets/Scripts/Inventory/InventoryDebugInput.cs','Assets/Scripts/Player/PlayerToolController.cs'}, changed
clone_old_changes = [p for p,sha in baseline.items() if not (copy/p).is_file() or digest(copy/p) != sha]
assert set(clone_old_changes) == set(changed+[scene]), clone_old_changes

def blocks(path):
    text = path.read_text(encoding='utf-8-sig')
    return {m[2]: (m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)}
old, new = blocks(root/'Logs/Step06-GameBefore.unity'), blocks(copy/scene)
assert old.keys() <= new.keys(), 'An old scene object was removed'
diffs = []
for key,(kind,previous) in old.items():
    after = new[key][1]
    if previous == after: continue
    diffs.append(dict(id=key,kind=kind))
    if kind == '4':
        # Only the Grid's child list may gain Farmland. All poses and parent references stay identical.
        strip = lambda t: re.sub(r'  m_Children:\n(?:  - .*\n)*','  m_Children:\n',t)
        assert strip(previous) == strip(after), f'Old transform changed: {key}'
        child_list = lambda t: re.search(r'  m_Children:\n((?:  - .*\n)*)',t).group(1).splitlines()
        assert set(child_list(previous)) <= set(child_list(after)), f'Old child removed: {key}'
    elif kind == '114' and 'FarmLab.InventoryDebugInput' in previous:
        assert re.sub(r'  seeds:\n(?:  - .*\n)*','',after) == previous, 'Old debug input changed beyond seeds'
    elif kind == '114' and re.search(r"  m_Text: ['\"]?EDITOR ",previous):
        assert re.sub(r'  m_Text: .*\n','',previous) == re.sub(r'  m_Text: .*\n','',after), 'Old hint layout changed'
        assert 'F9: seeds' in after
    else:
        raise AssertionError(f'Unexpected old scene block changed: type {kind}, id {key}')
assert len(diffs) == 3, diffs

# Old PNGs, all old metas, all historical scenes/prefabs and their property overrides are covered above.
png_count = sum(p.endswith('.png') for p in baseline)
meta_count = sum(p.endswith('.meta') for p in baseline)
new_assets = [p for p in (copy/'Assets').rglob('*') if p.is_file() and p.relative_to(copy).as_posix() not in baseline]
for p in new_assets:
    rel = p.relative_to(copy)
    if p.suffix == '.meta' and (root/rel).exists():
        guid = lambda f: re.search(r'^guid: (.*)$',f.read_text(encoding='utf-8'),re.M)[1]
        assert guid(p) == guid(root/rel), f'New GUID race: {rel}'
report = (copy/'Assets/Docs/Step06/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
assert '- FAIL:' not in report and 'Second Play restores' in report, 'Play acceptance is incomplete'
log = (root/'Logs/Step06-Play.log').read_text(encoding='utf-8',errors='replace')
assert 'STEP06_PLAY_CHECK_COMPLETE failures=0' in log and 'error CS' not in log
manifest = dict(oldFileChanges=clone_old_changes, oldSceneBlocks=len(old), newSceneBlocks=len(new), changedOldSceneBlocks=diffs,
                preservedOldPNGs=png_count,preservedOldMetas=meta_count, playPasses=report.count('- PASS:'),
                editorPasses=(copy/'Assets/Docs/Step06/VALIDATION.md').read_text(encoding='utf-8').count('- PASS:'),
                exportedFiles=[scene]+[p.relative_to(copy).as_posix() for p in new_assets])
if '--export' in sys.argv:
    assert not (copy/'Temp/UnityLockfile').exists(), 'Verification Unity has not shut down cleanly'
    for p in new_assets:
        rel = p.relative_to(copy)
        # README is authored in source after copy creation; leave source text current.
        if rel.as_posix() == 'Assets/Docs/Step06/README.md': continue
        dest = root/rel; dest.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(p,dest)
    shutil.copy2(copy/scene,root/scene)
    manifest['sceneSHA256'] = digest(root/scene)
    (root/'Logs/Step06-Export.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
else:
    (root/'Logs/Step06-Preflight.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2))
