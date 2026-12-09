"""Preflight every historical asset and scene block before writing the native Step10 increment."""
from pathlib import Path
from PIL import Image
import hashlib,json,re,shutil,sys

root=Path.cwd();copy=root/'.s10';scene='Assets/Scenes/Peninsula_Game.unity'
baseline=json.loads((root/'Logs/Step10-Baseline.json').read_text(encoding='utf-8'))
def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
assert digest(root/scene)==(root/'Logs/Step10-ExportGuard.txt').read_text().strip(),'Concurrent source scene edit'
assert not (copy/'Temp/UnityLockfile').exists(),'Owned Unity must exit'
allowed={'Assets/Scripts/Interaction/NpcInteractable.cs','Assets/Scripts/Inventory/InventoryUI.cs','Assets/Scripts/Player/PlayerToolController.cs','Assets/Scripts/WorldItems/PlayerDropInput.cs'}
source_changes=[p for p,h in baseline.items() if not (root/p).is_file() or digest(root/p)!=h]
clone_changes=[p for p,h in baseline.items() if not (copy/p).is_file() or digest(copy/p)!=h]
assert set(source_changes)==allowed,source_changes
assert set(clone_changes)==allowed|{scene},clone_changes
for p in (root/'Assets').rglob('*.cs'):assert p.read_bytes()==(copy/p.relative_to(root)).read_bytes(),f'Untested C#: {p}'
def blocks(path):
    t=path.read_text(encoding='utf-8-sig')
    return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',t,re.M|re.S)}
old,new=blocks(root/'Logs/Step10-GameBefore.unity'),blocks(copy/scene)
assert old.keys()<=new.keys(),'Historical scene block removed'
npc_assets={'546892589':'Grandpa','836871787':'Grandma','1172741759':'GranddaughterB','1189590554':'GranddaughterA'}
diffs=[]
for key,(kind,previous) in old.items():
    after=new[key][1]
    if previous==after:continue
    diffs.append(dict(id=key,kind=kind))
    if key in npc_assets:
        meta=(copy/'Assets/Data/NPC'/f'{npc_assets[key]}.asset.meta').read_text(encoding='utf-8');guid=re.search(r'^guid: (.*)$',meta,re.M)[1]
        added=f'  profile: {{fileID: 11400000, guid: {guid}, type: 2}}\n  inventory: {{fileID: 120769376}}\n  clock: {{fileID: 2047732363}}\n  dialogueUI: {{fileID: 735784085}}\n  initialFriendship: 0\n  friendship: 0\n  giftedToday: 0\n'
        assert after.replace(added,'')==previous and after.count(added)==1,f'NPC history changed: {key}'
    elif key=='1795720327':
        added='  profile: {fileID: 0}\n  inventory: {fileID: 0}\n  clock: {fileID: 0}\n  dialogueUI: {fileID: 0}\n  initialFriendship: 0\n  friendship: 0\n  giftedToday: 0\n'
        assert after.replace(added,'')==previous and after.count(added)==1,'Legacy sign changed'
    elif key=='120769377':assert after.replace('  inventoryUI: {fileID: 735784076}\n','')==previous
    elif key=='735784074':assert after.replace('  - component: {fileID: 735784085}\n','')==previous and 'FarmLab.NpcDialogueUI' in new['735784085'][1]
    elif key=='735784076':assert after.replace('  dialogueUI: {fileID: 735784085}\n','')==previous
    elif key=='735784080':assert after.replace('  - {fileID: 2015029628}\n','')==previous and 'm_Name: Step10_NpcDialogue\n' in new['2015029627'][1]
    else:raise AssertionError(f'Unexpected old scene change: {key}, type{kind}')
assert len(diffs)==9,diffs
for name,sheet,x,y in [('Grandpa','Lewis',64,64),('Grandma','Marnie',64,96),('GranddaughterA','Jas',64,32),('GranddaughterB','Jas',256,32)]:
    expected=Image.open(root/'Assets/素材'/f'{sheet}.png').convert('RGBA').crop((x,y,x+64,y+64))
    actual=Image.open(copy/'Assets/Art/NPC/Step10'/f'{name}.png').convert('RGBA')
    assert actual.size==(64,64) and actual.tobytes()==expected.tobytes(),f'Incorrect portrait: {name}'
new_assets=[p for p in (copy/'Assets').rglob('*') if p.is_file() and p.relative_to(copy).as_posix() not in baseline]
for p in new_assets:
    rel=p.relative_to(copy)
    if p.suffix=='.meta' and (root/rel).exists():
        guid=lambda f:re.search(r'^guid: (.*)$',f.read_text(encoding='utf-8'),re.M)[1]
        assert guid(p)==guid(root/rel),f'GUID race: {rel}'
    if p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),f'Missing meta: {rel}'
for name in ['README.md','NPC_ASSET_MAP.md','DELIVERY.md']:assert (root/'Assets/Docs/Step10'/name).read_bytes()==(copy/'Assets/Docs/Step10'/name).read_bytes()
report=(copy/'Assets/Docs/Step10/PLAYMODE_VALIDATION.md').read_text(encoding='utf-8')
data=(copy/'Assets/Docs/Step10/VALIDATION.md').read_text(encoding='utf-8')
assert '- FAIL:' not in report+data and report.count('- PASS:')==66 and data.count('- PASS:')==28
assert 'Second Play restores all4' in report and 'Legacy prompt still auto-closes' in report
main=(root/'Logs/Step10-Play.log').read_text(encoding='utf-8',errors='replace');reset=(root/'Logs/Step10-Reset.log').read_text(encoding='utf-8',errors='replace')
first=(root/'Logs/Step10-FirstPlayReport.md').read_text(encoding='utf-8')
assert first.count('- FAIL:')==1 and '- FAIL: Second Play restores all4' in first
assert 'STEP10_PLAY_CHECK_COMPLETE failures=1' in main and 'STEP10_PLAY_CHECK_COMPLETE failures=0' in reset
assert 'error CS' not in main+reset
manifest=dict(oldFileChanges=clone_changes,oldSceneBlocks=len(old),newSceneBlocks=len(new),changedOldSceneBlocks=diffs,
    preservedOldPNGs=sum(p.endswith('.png') for p in baseline),preservedOldMetas=sum(p.endswith('.meta') for p in baseline),
    editorPasses=28,playPasses=66,portraitPixelChecks=4,exportedFiles=[scene]+[p.relative_to(copy).as_posix() for p in new_assets])
if '--export' in sys.argv:
    for p in new_assets:
        dest=root/p.relative_to(copy);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
    shutil.copy2(copy/scene,root/scene);manifest['sceneSHA256']=digest(root/scene)
    (root/'Logs/Step10-Export.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
else:(root/'Logs/Step10-Preflight.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in manifest.items() if k!='exportedFiles'},indent=2))
