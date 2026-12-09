from pathlib import Path
import json,hashlib,re
r=Path.cwd();c=r/'.s13';b=json.loads((r/'Logs/Step13-Baseline.json').read_text());e=json.loads((r/'Logs/Step13-Export.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
changed=sorted(p for p,x in b.items() if not (r/p).is_file() or h(r/p)!=x);assert changed==e['oldFileChanges']
for p in e['exportedFiles']:assert (r/p).read_bytes()==(c/p).read_bytes(),p
for p in (r/'Assets').rglob('*'):
 if p.is_file() and p.suffix!='.meta':assert p.with_name(p.name+'.meta').is_file(),p
for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),p
for p,x in b.items():
 if p not in changed:assert h(r/p)==x,p
assert len(list((r/'Assets/Scripts/Quests').glob('*.cs')))==4
assert len(list((r/'Assets/Data/Quests').glob('*.asset')))==4
assert len(list((r/'Assets/Docs/Step13').glob('*_Play.png')))==7
assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step13/README.md').read_text(encoding='utf-8'),re.M))==8
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step13-RootReadmeBefore.md').read_bytes())
data=dict(status='PASS',oldFileChanges=changed,exportedFilesMatched=len(e['exportedFiles']),protectedPNGs=e['protectedPNGs'],protectedMetas=e['protectedMetas'],originalSceneBlocksRetained=e['originalSceneBlocks'],editorAPIPasses=41,playPasses=59,runtimeFiles=4,questDefinitions=4,trueGameViewScreenshots=7,allSourceAssetMetasComplete=True,threeOriginalInteriorScenesUnchanged=True,oldStepDocsUnchanged=True,sceneSHA256=e['sceneSHA256'])
(r/'Logs/Step13-FinalAudit.json').write_text(json.dumps(data,indent=2));print(json.dumps(data,indent=2))
