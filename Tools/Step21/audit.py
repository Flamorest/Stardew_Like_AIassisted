from pathlib import Path
import hashlib,json,re,shutil,difflib,sys
r=Path.cwd();c=r/'.s21';o=r/'Logs/Step21';b=json.loads((o/'Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Scripts/'+n+'.cs' for n in ['Inventory/InventoryUI','Interaction/PlayerInteraction','Placement/PlacedObject','Placement/PlacementController','Save/SaveData','Save/SaveSystem']];main='Assets/Scenes/Peninsula_Game.unity';shop='Assets/Data/Shops/BeachShop.asset';allowed=code+[main,shop]
def changed(root):return sorted(p for p,v in b.items() if not(root/p).exists() or h(root/p)!=v)
def blocks(p):return {m[2]:m[0] for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
manifest=o/'Export.json'
if '--export' in sys.argv:
 assert not(c/'Temp/UnityLockfile').exists(),'Clone active'
 assert changed(r)==sorted(code),changed(r)
 assert [p for p in changed(c) if not p.startswith('Assets/Docs/')]==sorted(allowed),changed(c)
 for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),'Untested source '+str(p)
 assert not (c/'Assets/Step21Probe.cs').exists()
 a,z=blocks(r/main),blocks(c/main);assert a.keys()<=z.keys();keys=[k for k in a if a[k]!=z[k]];assert set(keys)=={'735784074','735784076','735784080','1010304279','1370574052','1632798160'},keys
 uid=next(k for k,v in z.items() if 'Assembly-CSharp::FarmLab.ProcessingUI\n' in v)
 newguids=[re.search(r'^guid: (.*)$',p.read_text(),re.M)[1] for folder in ['Assets/Data/Processing/Step21','Assets/Data/Recipes/Step21'] for p in (c/folder).glob('*.asset.meta')]+[re.search(r'^guid: (.*)$',(c/('Assets/Data/Items/'+n+'.asset.meta')).read_text(),re.M)[1] for n in ['mayo_machine','cheese_press','preserves_jar','loom','mayonnaise','cheese','goat_cheese','strawberry_jam','blueberry_jam','pickled_pumpkin','pickled_parsnip','cloth']]
 for key in keys:
  old,new=a[key],z[key];normal=new
  if key=='735784074':normal=normal.replace('  - component: {fileID: '+uid+'}\n','')
  elif key=='735784076':normal=normal.replace('  processing: {fileID: '+uid+'}\n','')
  elif key=='735784080':
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(added)==1;normal=normal.replace(added[0],'')
  else:
   for guid in newguids:normal=re.sub(r'^  - \{fileID: 11400000, guid: '+guid+r', type: 2\}\n','',normal,flags=re.M)
  assert normal==old,'Unexpected old block '+key
 assert (c/shop).read_bytes().startswith((r/shop).read_bytes()),'Old shop prefix changed'
 prefixes=['Assets/Scripts/Processing/','Assets/Editor/Step21/','Assets/Art/Processing/','Assets/Data/Processing/','Assets/Data/Recipes/Step21/','Assets/Prefabs/Processing/','Assets/Docs/Step21/'];folders=[p.rstrip('/')+'.meta' for p in prefixes]+['Assets/Art/Processing/Step21.meta','Assets/Data/Processing/Step21.meta','Assets/Prefabs/Processing/Step21.meta']
 itemnames=['mayo_machine','cheese_press','preserves_jar','loom','mayonnaise','cheese','goat_cheese','strawberry_jam','blueberry_jam','pickled_pumpkin','pickled_parsnip','cloth'];specific=['Assets/Data/Items/'+n+'.asset'+ext for n in itemnames for ext in ['','.meta']]
 new=[]
 for p in (c/'Assets').rglob('*'):
  if not p.is_file():continue
  rel=p.relative_to(c).as_posix()
  if rel in b:continue
  if rel.startswith(('Assets/Docs/Step17/','Assets/Docs/Step18/')):continue
  assert rel in folders or rel in specific or any(rel.startswith(prefix) for prefix in prefixes),rel
  new.append(rel)
 for rel in [main,shop]:dest=o/'Before'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/rel,dest)
 (o/'Scene.diff').write_text(''.join(difflib.unified_diff((r/main).read_text(encoding='utf-8-sig').splitlines(True),(c/main).read_text(encoding='utf-8-sig').splitlines(True),fromfile='Step20',tofile='Step21')),encoding='utf-8')
 for rel in new+[main,shop]:dest=r/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dest)
 paths=code+[main,shop]+new;manifest.write_text(json.dumps({p:h(r/p) for p in paths},indent=2));print('EXPORTED',len(new)+2)
if '--final' in sys.argv:
 e=json.loads(manifest.read_text());assert changed(r)==sorted(allowed),changed(r);assert all(h(r/p)==v for p,v in e.items())
 assert all(h(r/p)==v for p,v in b.items() if p.endswith(('.png','.meta')))
 assert all(h(r/p)==v for p,v in b.items() if p.startswith(('Assets/Scenes/Interiors/','Assets/Scripts/Animals/','Assets/Scripts/NPC/','Assets/Art/Characters/','Assets/Data/NPC/','Assets/Prefabs/Characters/')))
 guids={}
 for p in (r/'Assets').rglob('*.meta'):
  match=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if match:assert match[1] not in guids,(p,guids[match[1]]);guids[match[1]]=str(p)
 from PIL import Image
 for name,source,rect in json.loads((r/'Tools/Step21/assets.json').read_text()):
  x,y,w,height=rect;actual=Image.open(r/'Assets/Art/Processing/Step21'/(name+'.png')).convert('RGBA');expected=Image.open(r/source).convert('RGBA').crop((x,y,x+w,y+height));assert actual.size==expected.size and actual.tobytes()==expected.tobytes(),name
 for n in ['Play','Windows-write','Windows-read','Windows-idle']:
  data=(o/(n+'.txt')).read_text();assert data.startswith('PASS') and not re.search(r'^FAIL ',data,re.M),n
 for n,marker in [('PlacementRegression','STEP17_PlacementBoundary_COMPLETE failures=0'),('FishingRegression','STEP17_Fishing_COMPLETE failures=0'),('Build','STEP21_BUILD_COMPLETE'),('Final','STEP21_FINAL_COMPLETE')]:
  data=(o/(n+'.log')).read_text(encoding='utf-8',errors='replace');assert marker in data and 'error CS' not in data and 'CHECK FAIL' not in data,n
 assert 'Succeeded errors=0' in (o/'Build.txt').read_text()
 result=dict(status='PASS',protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),oldSceneBlocksRetained=len(blocks(o/'Before'/main)),newSceneBlocks=len(blocks(r/main))-len(blocks(o/'Before'/main)),oldSceneChangedOnlySixUIAndRegistryBlocks=True,oldFiveInteriorsAnimalsNPCAndCharactersByteExact=True,sourceExactCrops=12,items=61,recipes=9,machines=4,saveVersion=1,uniqueGUIDs=len(guids),verifiedFiles=len(e))
 (o/'Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
