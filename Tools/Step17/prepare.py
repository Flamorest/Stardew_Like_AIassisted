from pathlib import Path
import json,hashlib,shutil
r=Path.cwd();logs=r/'Logs';baseline=logs/'Step17-Baseline.json';assert not baseline.exists(),'Baseline already recorded'
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
b={p.relative_to(r).as_posix():h(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (r/folder).rglob('*') if p.is_file()}
baseline.write_text(json.dumps(b,indent=2));backup=logs/'Step17-Before'
paths=['README.md','Assets/Scenes/Peninsula_Game.unity','Assets/Data/Shops/BeachShop.asset']+[p.relative_to(r).as_posix() for p in (r/'Assets/Scripts').rglob('*.cs')]
for name in paths:
 d=backup/name;d.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/name,d)
docs=[]
for step in ['03','09','12','14','15','16']:
 for name in ['README.md','DELIVERY.md']:
  p=r/'Assets/Docs'/('Step'+step)/name;docs.append(p.relative_to(r).as_posix()+'\n'+p.read_text(encoding='utf-8-sig'))
(logs/'Step17-PriorDocs.txt').write_text('\n\n'.join(docs),encoding='utf-8')
print('Protected files',len(b),'PNGs',sum(n.endswith('.png') for n in b),'metas',sum(n.endswith('.meta') for n in b))
