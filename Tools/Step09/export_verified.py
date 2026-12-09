"""Audit all historical files/scene blocks before exporting the owned native Unity result."""
from pathlib import Path
import hashlib, json, re, shutil, sys

root = Path.cwd()
copy = root / '.s9'
baseline = json.loads((root / 'Logs/Step09-Baseline.json').read_text(encoding='utf-8'))
scene = 'Assets/Scenes/Peninsula_Game.unity'
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()
assert digest(root/scene) == (root/'Logs/Step09-ExportGuard.txt').read_text().strip(), 'Source scene changed during verification'
assert not (copy/'Temp/UnityLockfile').exists(), 'Verification Unity must exit first'
for path in (root/'Assets').rglob('*.cs'):
    assert path.read_bytes() == (copy/path.relative_to(root)).read_bytes(), f'Untested source: {path}'
allowed = {'Assets/Scripts/Inventory/InventorySlots.cs', 'Assets/Scripts/Inventory/InventoryUI.cs'}
changed = [p for p,sha in baseline.items() if not (root/p).is_file() or digest(root/p) != sha]
assert set(changed) == allowed, changed
clone_changes = [p for p,sha in baseline.items() if not (copy/p).is_file() or digest(copy/p) != sha]
assert set(clone_changes) == allowed | {scene}, clone_changes

def blocks(path):
    text = path.read_text(encoding='utf-8-sig')
    return {m[2]: (m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)}
old,new = blocks(root/'Logs/Step09-GameBefore.unity'),blocks(copy/scene)
assert old.keys() <= new.keys(), 'Old scene object removed'
diffs=[]
for key,(kind,previous) in old.items():
    after=new[key][1]
    if after==previous: continue
    diffs.append(dict(id=key,kind=kind))
    if key=='120769373' and kind=='1001':
        # Append only the wallet to the existing player's added components.
        added='    - targetCorrespondingSourceObject: {fileID: 8511585347156140306, guid: 7f9e09117c4495e479b612dda9b8a7f6, type: 3}\n      insertIndex: -1\n      addedObject: {fileID: 120769380}\n'
        assert after.count(added)==1 and after.replace(added,'')==previous
        assert 'FarmLab.PlayerWallet' in new['120769380'][1]
    elif key=='735784074' and kind=='1':
        added='  - component: {fileID: 735784084}\n'
        assert after.replace(added,'')==previous and 'FarmLab.ShopUI' in new['735784084'][1]
    elif key=='735784076' and kind=='114':
        assert after.replace('  shopUI: {fileID: 735784084}\n','')==previous
    elif key=='735784080' and kind=='224':
        assert after.replace('  - {fileID: 3751492}\n','')==previous
        assert 'm_Name: Step09_Shop\n' in new['3751491'][1]
    elif key=='1897434767' and kind=='1001':
        added='    m_AddedGameObjects:\n    - targetCorrespondingSourceObject: {fileID: 5473440435157286180, guid: fef90ac53a02d6043a5fb3f8cd263336, type: 3}\n      insertIndex: -1\n      addedObject: {fileID: 399307495}\n'
        assert after.replace(added,'    m_AddedGameObjects: []\n')==previous
        assert 'm_Name: Step09_ShopDoor\n' in new['399307494'][1]
    else: raise AssertionError(f'Unexpected historical block changed: {key} type {kind}')
assert len(diffs)==5, diffs

new_assets = [p for p in (copy/'Assets').rglob('*') if p.is_file() and p.relative_to(copy).as_posix() not in baseline]
for p in new_assets:
    rel=p.relative_to(copy)
    if p.suffix=='.meta' and (root/rel).exists():
        guid=lambda f:re.search(r'^guid: (.*)$',f.read_text(encoding='utf-8'),re.M)[1]
        assert guid(p)==guid(root/rel), f'GUID race: {rel}'
    if p.suffix!='.meta': assert p.with_name(p.name+'.meta').is_file(), f'Missing meta: {rel}'
report=(copy/'Assets/Docs/Step09/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
data=(copy/'Assets/Docs/Step09/VALIDATION.md').read_text(encoding='utf-8')
assert '- FAIL:' not in report+data and report.count('- PASS:')==58 and data.count('- PASS:')==40
assert 'Second Play restores300G' in report and 'Morning/day transition clears night shade' in report
main=(root/'Logs/Step09-Play.log').read_text(encoding='utf-8',errors='replace')
lighting=(root/'Logs/Step09-Lighting.log').read_text(encoding='utf-8',errors='replace')
# Initial full run used an inherited completion tag; only the label was corrected for the supplement.
assert 'STEP08_PLAY_CHECK_COMPLETE failures=0' in main and 'STEP09_PLAY_CHECK_COMPLETE failures=0' in lighting
assert 'error CS' not in main+lighting
for name in ['README.md','DELIVERY.md']:
    assert (root/'Assets/Docs/Step09'/name).read_bytes()==(copy/'Assets/Docs/Step09'/name).read_bytes()
manifest=dict(oldFileChanges=clone_changes,oldSceneBlocks=len(old),newSceneBlocks=len(new),changedOldSceneBlocks=diffs,
              preservedOldPNGs=sum(p.endswith('.png') for p in baseline),preservedOldMetas=sum(p.endswith('.meta') for p in baseline),
              editorPasses=data.count('- PASS:'),playPasses=report.count('- PASS:'),
              exportedFiles=[scene]+[p.relative_to(copy).as_posix() for p in new_assets])
if '--export' in sys.argv:
    for p in new_assets:
        dest=root/p.relative_to(copy);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
    shutil.copy2(copy/scene,root/scene)
    manifest['sceneSHA256']=digest(root/scene)
    (root/'Logs/Step09-Export.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
else:
    (root/'Logs/Step09-Preflight.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2))
