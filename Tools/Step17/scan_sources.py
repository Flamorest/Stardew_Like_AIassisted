from pathlib import Path
from PIL import Image,ImageDraw
import json,hashlib
r=Path.cwd();out=r/'Logs/Step17-SourceScan';out.mkdir(parents=True,exist_ok=True)
names=['行走','斧头','镐子','锄头','水壶','钓鱼_起钩','钓鱼_中','钓鱼_拉扯中','钓鱼_钓起','Aquarium Fishes','tools2']
inventory=[]
for name in names:
 p=r/'Assets/素材'/(name+'.png');im=Image.open(p);rgba=im.convert('RGBA');a=rgba.getchannel('A');hist=a.histogram()
 inventory.append(dict(name=p.name,size=im.size,mode=im.mode,alphaBounds=a.getbbox(),transparent=hist[0],opaque=hist[255],partial=sum(hist[1:255]),mtime=p.stat().st_mtime,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
 preview=rgba.copy();preview.thumbnail((900,800),Image.Resampling.NEAREST);bg=Image.new('RGBA',preview.size,'#263e3b');bg.alpha_composite(preview);bg.convert('RGB').save(out/(name+'.png'))
(out/'inventory.json').write_text(json.dumps(inventory,ensure_ascii=False,indent=2),encoding='utf-8')
for item in inventory:print(item['name'].encode('unicode_escape').decode(),item['size'],item['mode'],'alpha0',item['transparent'],'partial',item['partial'])
