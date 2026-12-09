from pathlib import Path
import shutil
r=Path.cwd();c=r/'.s23'
for folder in ['Assets/Scripts','Assets/Editor/Step23','Assets/Art/Mine','Assets/Docs/Step23']:
 for p in (r/folder).rglob('*'):
  if p.is_file():q=c/p.relative_to(r);q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q)
