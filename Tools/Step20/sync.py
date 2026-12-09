from pathlib import Path
import shutil
r=Path.cwd();c=r/'.s20'
for p in (r/'Assets').rglob('*.cs'):
 q=c/p.relative_to(r);q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q)
for folder in ['Assets/Art/Animals','Assets/Docs/Step20']:
 for p in (r/folder).rglob('*'):
  if p.is_file():q=c/p.relative_to(r);q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q)
print('Synced code/art/docs; native scenes retained')
