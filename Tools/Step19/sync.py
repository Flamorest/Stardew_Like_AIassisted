from pathlib import Path
import shutil
r=Path.cwd();c=r/'.s19'
for p in (r/'Assets').rglob('*.cs'):
 d=c/p.relative_to(r);d.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,d)
for p in (r/'Assets/Docs/Step19').glob('*'):
 if p.is_file():shutil.copy2(p,c/p.relative_to(r))
print('Synced source / Step19 docs only; clone scene retained')
