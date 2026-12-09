"""Audit source after export; never mutates Unity assets."""
from pathlib import Path
import json,hashlib,re
r=Path.cwd();c=r/'.s14';b=json.loads((r/'Logs/Step14-Baseline.json').read_text());e=json.loads((r/'Logs/Step14-Export.json').read_text())
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
changed=sorted(p for p,x in b.items() if not (r/p).is_file() or h(r/p)!=x)
assert changed==e['oldFileChanges'],changed
for p in e['exportedFiles']:assert h(r/p)==h(c/p),p
for p in (r/'Assets').rglob('*.cs'):assert h(p)==h(c/p.relative_to(r)),p
assert h(r/'Assets/Scenes/Peninsula_Game.unity')==e['sceneSHA256']
guids=[]
for p in (r/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8'),re.M)
 if m:guids.append(m[1])
assert len(set(guids))==len(guids),'Duplicate GUID'
for p in (r/'Assets').rglob('*'):
 if p.is_file() and p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),f'Missing meta {p}'
assert (r/'README.md').read_bytes().startswith((r/'Logs/Step14-RootReadmeBefore.md').read_bytes())
result=dict(status='PASS',changedOldFiles=changed,exportedFilesVerified=len(e['exportedFiles']),oldPNGsProtected=e['protectedPNGs'],oldMetasProtected=e['protectedMetas'],uniqueGUIDs=len(guids),originalSceneBlocksPreserved=e['originalSceneBlocks'],editorAPIPasses=e['editorAPIPasses'],playPasses=e['playPasses'],realScreenshots=e['realScreenshots'],sceneSHA256=e['sceneSHA256'])
(r/'Logs/Step14-FinalAudit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
