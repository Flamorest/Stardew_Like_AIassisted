from pathlib import Path
import hashlib,json,re
r=Path.cwd();c=r/'.s17';b=json.loads((r/'Logs/Step17-Baseline.json').read_text());e=json.loads((r/'Logs/Step17-Export.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
changed=sorted(p for p,v in b.items() if not (r/p).is_file() or h(r/p)!=v)
assert changed==sorted(e['oldCodeChanges']+e['nativeChanges']),changed
for p,digest in e['verifiedFileHashes'].items():assert h(r/p)==digest,p
assert h(r/'Assets/Scripts/Save/SaveData.cs')==b['Assets/Scripts/Save/SaveData.cs']
guids={}
for p in (r/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
 if m:assert m[1] not in guids,(p,guids.get(m[1]));guids[m[1]]=p.relative_to(r).as_posix()
for p in (r/'Assets').rglob('*'):
 if p.is_file() and p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),p
result={k:v for k,v in e.items() if k not in ['mainScene','exportedFiles','oldCodeChanges','verifiedFileHashes']}
result.update(exportedFilesMatched=len(e['exportedFiles']),allGUIDsUnique=len(guids),oldMainSceneBlocksRetained=e['mainScene']['oldBlocks'],SaveDataV1ByteExact=True,sourceSceneSHA256=h(r/'Assets/Scenes/Peninsula_Game.unity'))
(r/'Logs/Step17-FinalAudit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
