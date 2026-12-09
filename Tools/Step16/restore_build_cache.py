from pathlib import Path
import difflib,hashlib,json,shutil
r=Path.cwd();c=r/'.s16';baseline=json.loads((r/'Logs/Step16-Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
for name in ['Assets/UniversalRenderPipelineGlobalSettings.asset','Assets/Settings/UniversalRP.asset','ProjectSettings/ProjectSettings.asset']:
 assert h(r/name)==baseline[name],f'Source changed concurrently: {name}'
 if h(c/name)==baseline[name]:continue
 diff=''.join(difflib.unified_diff((r/name).read_text(encoding='utf-8-sig').splitlines(True),(c/name).read_text(encoding='utf-8-sig').splitlines(True),fromfile='source baseline',tofile='Unity build cache'))
 (r/'Logs'/('Step16-BuildChanged-'+Path(name).name+'.diff')).write_text(diff,encoding='utf-8')
 shutil.copy2(r/name,c/name);print('Restored native build cache',name)
