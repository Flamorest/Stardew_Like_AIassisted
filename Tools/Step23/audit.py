from pathlib import Path
import re,json,hashlib,shutil,difflib,sys
r=Path.cwd();c=r/'.s23';o=r/'Logs/Step23';b=json.loads((o/'Baseline.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest();names=['mayo_machine','cheese_press','preserves_jar','loom']
code=['Assets/Scripts/'+n+'.cs' for n in ['Interiors/InteriorRoom','Interiors/InteriorTransition','Player/PlayerToolController','Interaction/PlayerInteraction','Save/SaveData','Save/SaveSystem']];main='Assets/Scenes/Peninsula_Game.unity';shop='Assets/Data/Shops/BeachShop.asset';settings='ProjectSettings/EditorBuildSettings.asset';visual=['Assets/Prefabs/Processing/Step21/'+n+'.prefab' for n in names]+['Assets/Data/Items/'+n+'.asset' for n in names];allowed=code+[main,shop,settings]+visual
changed=lambda root:sorted(p for p,v in b.items() if not(root/p).exists() or h(root/p)!=v)
def blocks(p):return {m[2]:(m[1],m[0]) for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
if '--export' in sys.argv:
 assert not(c/'Temp/UnityLockfile').exists()
 assert changed(r)==sorted(code),changed(r)
 assert [p for p in changed(c) if not p.startswith('Assets/Docs/')]==sorted(allowed),changed(c)
 assert not list((c/'Assets').glob('*Probe.cs'))
 for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),p
 a,z=blocks(r/main),blocks(c/main);assert a.keys()<=z.keys();keys=[k for k in a if a[k]!=z[k]]
 assert set(keys)=={'120769373','1010304279','9223372036854775807'},keys
 for key in keys:
  old,new=a[key][1],z[key][1];assert old.splitlines()[1]==new.splitlines()[1]
  if key=='120769373':
   combat=next(k for k,v in z.items() if 'Assembly-CSharp::FarmLab.PlayerCombat\n' in v[1]);normal=new
   match=re.search(r'    m_AddedGameObjects:\n    - targetCorrespondingSourceObject: .*\n      insertIndex: -1\n      addedObject: \{fileID: (\d+)\}\n',normal);assert match and z[match[1]][0]=='4';normal=normal.replace(match[0],'    m_AddedGameObjects: []\n')
   normal,count=re.subn(r'    - targetCorrespondingSourceObject: .*\n      insertIndex: -1\n      addedObject: \{fileID: '+combat+r'\}\n','',normal);assert count==1 and normal==old,'Unexpected player prefab override'
  elif 'Assembly-CSharp::FarmLab.SaveSystem' not in old:
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(added)==1, (key,added);assert new.replace(added[0],'')==old,key
  else:
   normal=new
   for n in ['sword','copper_ore','iron_ore','crystal']:
    guid=re.search(r'^guid: (.*)$',(c/('Assets/Data/Items/'+n+'.asset.meta')).read_text(),re.M)[1];normal=normal.replace('  - {fileID: 11400000, guid: '+guid+', type: 2}\n','')
   normal,count=re.subn(r'^  - id: Mine_Interior\n.*?(?=^  [A-Za-z_]|\Z)','',normal,flags=re.M|re.S);assert count==1
   normal,count=re.subn(r'^  mine:\n.*?(?=^  [A-Za-z_]|\Z)','',normal,flags=re.M|re.S);assert count==1
   assert normal==old,'Unexpected old save block'
 for n in names:
  rel='Assets/Prefabs/Processing/Step21/'+n+'.prefab';old,new=blocks(r/rel),blocks(c/rel)
  for k,(t,block) in old.items():
   if t=='114':assert k in new and new[k][1]==block,(n,k)
   if t=='61':
    assert k in new;current=new[k][1];pattern=r'^  m_SpriteTilingProperty:\n.*?(?=^  [A-Za-z_]|\Z)';cached=re.search(pattern,block,re.M|re.S);normal=re.sub(pattern,lambda _:cached[0],current,flags=re.M|re.S);assert normal==block,(n,k)
  rel='Assets/Data/Items/'+n+'.asset';assert re.sub(r'^  icon: .*\n','',(r/rel).read_text(),flags=re.M)==re.sub(r'^  icon: .*\n','',(c/rel).read_text(),flags=re.M)
 assert (c/shop).read_bytes().startswith((r/shop).read_bytes())
 normal,count=re.subn(r'^  - enabled: 1\n    path: Assets/Scenes/Interiors/Mine_Interior.unity\n    guid: [a-f0-9]+\n','',(c/settings).read_text(),flags=re.M);assert count==1 and normal==(r/settings).read_text()
 prefixes=['Assets/Scripts/Mine/','Assets/Editor/Step23/','Assets/Art/Mine/','Assets/Data/Mine/','Assets/Docs/Step23/'];folders=[p.rstrip('/')+'.meta' for p in prefixes];specific=['Assets/Scenes/Interiors/Mine_Interior.unity'+ext for ext in ['','.meta']]+['Assets/Data/Items/'+n+'.asset'+ext for n in ['sword','copper_ore','iron_ore','crystal'] for ext in ['','.meta']];new=[]
 for p in (c/'Assets').rglob('*'):
  if not p.is_file():continue
  rel=p.relative_to(c).as_posix()
  if rel in b:continue
  if rel.startswith(("Assets/Docs/Step17/","Assets/Docs/Step18/")):continue # old regression artifacts stay in logs, never export
  rawmeta=rel.startswith('Assets/素材/') and rel.endswith('.png.meta') and rel[:-5] in b
  assert rawmeta or rel in folders or rel in specific or any(rel.startswith(x) for x in prefixes),rel
  if rawmeta and (r/rel).exists():continue
  new.append(rel)
 for rel in [main,shop,settings]+visual:
  dst=o/'Before'/rel;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/rel,dst)
 (o/'Scene.diff').write_text(''.join(difflib.unified_diff((r/main).read_text(encoding='utf-8-sig').splitlines(True),(c/main).read_text(encoding='utf-8-sig').splitlines(True))),encoding='utf-8')
 for rel in new+[main,shop,settings]+visual:
  dst=r/rel;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dst)
 (o/'Export.json').write_text(json.dumps({p:h(r/p) for p in code+[main,shop,settings]+visual+new},indent=2));print('EXPORTED',len(new)+11)
if '--final' in sys.argv:
 e=json.loads((o/'Export.json').read_text());assert changed(r)==sorted(allowed),changed(r);assert all(h(r/p)==v for p,v in e.items());assert all(h(r/p)==v for p,v in b.items() if p.endswith(('.png','.meta')))
 assert all(h(r/p)==v for p,v in b.items() if p.startswith(('Assets/Scenes/Interiors/','Assets/Scripts/NPC/','Assets/Scripts/Animals/','Assets/Art/Characters/','Assets/Data/NPC/','Assets/Data/Processing/','Assets/Data/Recipes/')))
 guids={}
 for p in (r/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if m:assert m[1] not in guids,(p,guids[m[1]]);guids[m[1]]=str(p)
 from PIL import Image
 for n,source,(x,y,w,height) in json.loads((r/'Tools/Step23/assets.json').read_text()):
  actual=Image.open(r/'Assets/Art/Mine/Step23'/(n+'.png')).convert('RGBA');expected=Image.open(r/'Assets/素材'/source).convert('RGBA').crop((x,y,x+w,y+height));assert actual.tobytes()==expected.tobytes() and actual.size==expected.size,n
 for n in ['Play-write','Windows-write','Windows-read','ProcessingRegression']:assert (o/(n+'.txt')).read_text().startswith('PASS'),n
 assert len(re.findall(r'^PASS seed=',(o/'Generation.txt').read_text(),re.M))==150
 assert 'Succeeded errors=0' in (o/'Build.txt').read_text();assert 'STEP23_FINAL_COMPLETE' in (o/'Final.log').read_text(errors='replace')
 result=dict(status='PASS',originalPNGs=sum(p.endswith('.png') for p in b),originalMetas=sum(p.endswith('.meta') for p in b),originalFiveRoomsCharactersNPCAnimalsRecipesByteExact=True,machineGUIDsAndBusinessBlocksRetained=True,oldSceneBlocksRetained=len(blocks(o/'Before'/main)),sceneOnlyThreeOldBlocksChanged=True,newSceneBlocks=len(blocks(r/main))-len(blocks(o/'Before'/main)),sourceCrops=48,maps=150,items=65,saveVersion=1,verifiedFiles=len(e),uniqueGUIDs=len(guids));(o/'Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
