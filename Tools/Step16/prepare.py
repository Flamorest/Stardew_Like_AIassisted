from pathlib import Path
import hashlib,json,shutil,re
from PIL import Image
r=Path.cwd()
out=r/'Logs';out.mkdir(exist_ok=True)
hashfile=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
b={p.relative_to(r).as_posix():hashfile(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (r/folder).rglob('*') if p.is_file()}
assert not (out/'Step16-Baseline.json').exists(),'Baseline already exists'
(out/'Step16-Baseline.json').write_text(json.dumps(b,indent=2))
backup=out/'Step16-Before';backup.mkdir()
for name in ['Assets/Scenes/Peninsula_Game.unity','README.md']+list(str(p.relative_to(r)) for p in (r/'Assets/Scenes/Interiors').glob('*.unity'))+list(str(p.relative_to(r)) for p in (r/'Assets/Scripts').rglob('*.cs')):
 d=backup/name;d.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/name,d)
docs=[]
for p in sorted((r/'Assets/Docs').glob('Step*/README.md'))+sorted((r/'Assets/Docs').glob('Step*/DELIVERY.md')):
 docs.append(p.relative_to(r).as_posix()+'\n'+p.read_text(encoding='utf-8-sig'))
(out/'Step16-PriorDocs.txt').write_text('\n\n'.join(docs),encoding='utf-8')
audio=[p.relative_to(r).as_posix() for p in (r/'Assets').rglob('*') if p.suffix.lower() in ['.wav','.ogg','.mp3','.aiff','.aif','.flac']]
(out/'Step16-AudioInventory.json').write_text(json.dumps(audio))
print('baseline',len(b),'metas',sum(p.endswith('.meta') for p in b),'png',sum(p.endswith('.png') for p in b),'audio',audio)
