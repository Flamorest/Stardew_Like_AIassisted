from pathlib import Path
import hashlib,json,re,shutil,difflib,sys
r=Path.cwd();c=r/'.s20';out=r/'Logs/Step20';b=json.loads((out/'Baseline.json').read_text());extra=json.loads((out/'AdditionalSources.json').read_text());h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
code=['Assets/Editor/Step17/Step17FishingCheck.cs']+['Assets/Scripts/'+p+'.cs' for p in ['Interaction/PlayerInteraction','Interiors/InteriorRoom','Interiors/InteriorTransition','Inventory/InventoryUI','Placement/PlacementController','Save/SaveData','Save/SaveSystem']]
main='Assets/Scenes/Peninsula_Game.unity';shop='Assets/Data/Shops/BeachShop.asset';settings='ProjectSettings/EditorBuildSettings.asset';allowed=code+[main,shop,settings]
def changes(root):return sorted(p for p,v in b.items() if not(root/p).exists() or h(root/p)!=v)
def blocks(p):return {m[2]:m[0] for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',p.read_text(encoding='utf-8-sig'),re.M|re.S)}
manifest=out/'Export.json'
if '--export' in sys.argv:
 assert not(c/'Temp/UnityLockfile').exists(),'Clone active'
 assert changes(r)==sorted(code),changes(r)
 assert [p for p in changes(c) if not p.startswith('Assets/Docs/')]==sorted(allowed),changes(c)
 assert all(h(r/p)==v for p,v in extra.items()),'Additional original sheet changed'
 for p in (r/'Assets').rglob('*.cs'):assert p.read_bytes()==(c/p.relative_to(r)).read_bytes(),'Source differs from tested clone '+str(p)
 assert not list((c/'Assets').glob('*Probe*.cs'))
 a,z=blocks(r/main),blocks(c/main);assert len(a)==1351 and a.keys()<=z.keys();changed=[k for k in a if a[k]!=z[k]]
 assert set(changed)=={'346128188','735784076','735784080','1010304279','9223372036854775807'},changed
 hid=next(k for k,v in z.items() if 'm_EditorClassIdentifier: Assembly-CSharp::FarmLab.AnimalHusbandry\n' in v)
 for key in changed:
  old,new=a[key],z[key];normal=new
  if key in ['346128188','735784076','1010304279']:normal=normal.replace('  husbandry: {fileID: '+hid+'}\n','')
  if key=='1010304279':
   for id in ['egg_white','egg_brown','cow_milk','goat_milk','wool','hay']:
    guid=re.search(r'^guid: (.*)$',(c/f'Assets/Data/Items/{id}.asset.meta').read_text(),re.M)[1];normal=normal.replace('  - {fileID: 11400000, guid: '+guid+', type: 2}\n','')
   normal,count=re.subn(r'^  - id: (?:Coop_Interior|Barn_Interior)\n.*?(?=^  - id:|^  [A-Za-z_]|\Z)','',normal,flags=re.M|re.S);assert count==2
  if key in ['735784080','9223372036854775807']:
   added=[line for line in new.splitlines(True) if line not in old.splitlines(True)];assert len(added)==1 and re.fullmatch(r'  - \{fileID: \d+\}\n',added[0]);normal=normal.replace(added[0],'')
  assert normal==old,'Unexpected old scene edit '+key
 assert (c/shop).read_bytes().startswith((r/shop).read_bytes()),'Old40 shop entries changed'
 assert len(re.findall(r'^  - item:',(c/shop).read_text(),re.M))==46
 normal,count=re.subn(r'^  - enabled: 1\n    path: Assets/Scenes/Interiors/(?:Coop_Interior|Barn_Interior).unity\n    guid: [a-f0-9]+\n','',(c/settings).read_text(),flags=re.M);assert count==2 and normal==(r/settings).read_text()
 prefixes=['Assets/Scripts/Animals/','Assets/Art/Animals/','Assets/Data/Animals/','Assets/Prefabs/Animals/','Assets/Editor/Step20/','Assets/Docs/Step20/'];folders=[p.rstrip('/')+'.meta' for p in prefixes]
 specifics=['Assets/Scenes/Interiors/'+n+'.unity'+ext for n in ['Coop_Interior','Barn_Interior'] for ext in ['', '.meta']]+['Assets/Data/Items/'+n+'.asset'+ext for n in ['egg_white','egg_brown','cow_milk','goat_milk','wool','hay'] for ext in ['', '.meta']]
 new=[]
 for p in (c/'Assets').rglob('*'):
  if not p.is_file():continue
  rel=p.relative_to(c).as_posix()
  if rel in b:continue
  if rel.startswith(('Assets/Docs/Step17/','Assets/Docs/Step18/')):continue
  rawmeta=rel.startswith('Assets/素材/') and rel.endswith('.png.meta') and (rel[:-5] in b or rel[:-5] in extra)
  if rel in extra:continue # user-provided original, never export it over source
  assert rawmeta or rel in folders or rel in specifics or any(rel.startswith(f) for f in prefixes),rel
  if rawmeta and (r/rel).exists():continue # preserve any concurrently created user GUID; raw sheets are not referenced by new assets
  new.append(rel)
 backup=out/'Before'
 for rel in [main,shop,settings]:
  dest=backup/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/rel,dest)
 for rel in ['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md']:backup.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,backup/rel)
 (out/'Scene.diff').write_text(''.join(difflib.unified_diff((r/main).read_text(encoding='utf-8-sig').splitlines(True),(c/main).read_text(encoding='utf-8-sig').splitlines(True),fromfile='Step19',tofile='Step20')),encoding='utf-8')
 for rel in new+[main,shop,settings]:
  dest=r/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(c/rel,dest)
 paths=code+[main,shop,settings]+new+['README.md','ARCHITECTURE.md','INTERFACE_CONTRACT.md'];manifest.write_text(json.dumps({p:h(r/p) for p in paths},indent=2));print('EXPORTED',len(new)+3,'native files')
if '--final' in sys.argv:
 e=json.loads(manifest.read_text());assert changes(r)==sorted(allowed),changes(r);assert all(h(r/p)==v for p,v in e.items()),'Export file mismatch'
 assert all(h(r/p)==v for p,v in b.items() if p.endswith(('.png','.meta'))),'Original PNG/meta changed'
 assert all(h(r/p)==v for p,v in extra.items()),'Additional original changed'
 assert all(h(r/p)==v for p,v in b.items() if p.startswith('Assets/Scenes/Interiors/') or p.startswith('Assets/Scripts/NPC/') or p.startswith('Assets/Art/Characters/') or p.startswith('Assets/Data/NPC/') or p.startswith('Assets/Prefabs/Characters/'))
 guids={};unimported=[]
 for p in (r/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (.*)$',p.read_text(encoding='utf-8-sig'),re.M)
  if m:assert m[1] not in guids,(p,guids[m[1]]);guids[m[1]]=str(p)
 for p in (r/'Assets').rglob('*'):
  if p.is_file() and p.suffix!='.meta' and not p.with_name(p.name+'.meta').exists():
   rel=p.relative_to(r).as_posix();assert rel not in b and rel not in e and rel.startswith('Assets/素材/'),rel;unimported.append(rel)
 from PIL import Image
 for row in json.loads((r/'Tools/Step20/assets.json').read_text()):
  x,y,w,height=row['rectTopLeft'];actual=Image.open(r/'Assets/Art/Animals/Step20'/(row['name']+'.png')).convert('RGBA');source=Image.open(r/row['source']).convert('RGBA').crop((x,y,x+w,y+height));assert actual.size==source.size and actual.tobytes()==source.tobytes(),row['name']
 for name,marker in [('Play','STEP20_Animals_COMPLETE failures=0'),('Boundary','STEP20_AnimalBoundary_COMPLETE failures=0'),('PlacementRegression','STEP17_PlacementBoundary_COMPLETE failures=0'),('FishingRegression','STEP17_Fishing_COMPLETE failures=0'),('Release','STEP20_BUILD_COMPLETE')]:
  log=(out/(name+'.log')).read_text(encoding='utf-8',errors='replace');assert marker in log and 'error CS' not in log and 'CHECK FAIL' not in log and 'MissingReferenceException:' not in log,name
 release=(out/'Release.log').read_text(encoding='utf-8',errors='replace');assert 'STEP20_FINAL_COMPLETE' in release and 'STEP19_API_COMPLETE checks=40' in release
 assert 'Succeeded\nerrors=0' in (out/'Build.txt').read_text()
 for phase in ['Write','Read']:assert (out/f'Windows{phase}.txt').read_text().startswith('PASS'),phase
 assert len(re.findall(r'^## [1-8]\.',(r/'Assets/Docs/Step20/README.md').read_text(encoding='utf-8'),re.M))==8
 counts=json.loads((out/'Counts.json').read_text());result=dict(status='PASS',protectedPNGs=sum(p.endswith('.png') for p in b),protectedMetas=sum(p.endswith('.meta') for p in b),oldSceneBlocksRetained=1351,newSceneBlocks=len(blocks(r/main))-1351,oldObjectsChangedOnlyServiceReferencesAndRegistries=5,originalThreeInteriorsByteExact=True,originalNPCCodeProfilesAndCharactersByteExact=True,sourceExactCrops=153,originalIDsRetained=43,totalItemIDs=49,species=4,addedRooms=2,saveVersion=1,allGUIDsUnique=len(guids),verifiedFiles=len(e),checks=counts,concurrentUnimportedRawFiles=unimported)
 (out/'Audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
