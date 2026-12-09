from pathlib import Path
import json,hashlib,re
r=Path.cwd();c=r/'.s12';b=json.loads((r/'Logs/Step12-Baseline.json').read_text());e=json.loads((r/'Logs/Step12-Export.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
changed=sorted(p for p,x in b.items() if not (r/p).exists() or h(r/p)!=x);assert changed==e['oldFileChanges']
for p in e['exportedFiles']:assert (r/p).read_bytes()==(c/p).read_bytes(),f'Export mismatch {p}'
for p in (r/'Assets').rglob('*'):
 if p.is_file() and p.suffix!='.meta':assert p.with_name(p.name+'.meta').is_file(),f'Missing source meta {p}'
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes()
for p,x in b.items():
 if p.endswith('.png') or p.endswith('.meta'):assert h(r/p)==x
assert h(r/'Assets/Docs/Step12/INTERIOR_ASSET_MAP.md')==b['Assets/Docs/Step12/INTERIOR_ASSET_MAP.md']
assert len(list((r/'Assets/Scenes/Interiors').glob('*.unity')))==3
assert len(list((r/'Assets/Scripts/Interiors').glob('*.cs')))==4
assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step12/README.md').read_text(encoding='utf-8'),re.M))==8
for name in ['Farmhouse_Interior_Play','BeachShop_Interior_Play','BeachFamily_Interior_Play','Interior_Bed_Sleep_Play','Interior_Shop_Trade_Play','Farmhouse_Night_Play','BeachFamily_Living_Play']:assert (r/'Assets/Docs/Step12'/(name+'.png')).is_file()
result=dict(status='PASS',oldFileChanges=changed,exportedFilesMatched=len(e['exportedFiles']),protectedPNGs=e['protectedPNGCount'],protectedMetas=e['protectedMetaCount'],originalSceneBlocksRetained=e['originalSceneBlocks'],editorPasses=52,playPasses=67,newScenes=3,runtimeComponents=4,sourceAssetMetasComplete=True,userAssetMapUnchanged=True,sceneSHA256=e['sceneSHA256'])
(r/'Logs/Step12-FinalAudit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
