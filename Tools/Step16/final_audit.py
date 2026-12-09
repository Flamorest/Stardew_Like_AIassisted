from pathlib import Path
import hashlib,json,re
r=Path.cwd();c=r/'.s16';b=json.loads((r/'Logs/Step16-Baseline.json').read_text());e=json.loads((r/'Logs/Step16-Export.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
changed=sorted(p for p,v in b.items() if not (r/p).is_file() or h(r/p)!=v)
scenes=[d['scene'] for d in e['sceneDiffs']]
assert changed==sorted(e['oldCodeChanges']+scenes),changed
for p in e['exportedFiles']:
 if c.exists():assert (r/p).read_bytes()==(c/p).read_bytes(),p
 else:assert h(r/p)==e['verifiedFileHashes'][p],p
for p,digest in e.get('verifiedFileHashes',{}).items():assert h(r/p)==digest,p
assert h(r/'Assets/Scripts/Save/SaveData.cs')==b['Assets/Scripts/Save/SaveData.cs']
guids={}
for p in (r/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
 if m:assert m[1] not in guids,(p,guids.get(m[1]));guids[m[1]]=str(p.relative_to(r))
for p in (r/'Assets').rglob('*'):
 if p.is_file() and p.suffix!='.meta':assert p.with_name(p.name+'.meta').exists(),p
result={k:v for k,v in e.items() if k not in ['sceneDiffs','exportedFiles','oldCodeChanges','verifiedFileHashes']}
result.update(exportedFilesMatched=len(e['exportedFiles']),allGUIDsUnique=len(guids),oldSceneBlocksRetained={d['scene']:d['oldBlocks'] for d in e['sceneDiffs']},SaveDataV1ByteExact=True,sourceSceneSHA256=h(r/'Assets/Scenes/Peninsula_Game.unity'))
(r/'Logs/Step16-FinalAudit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
