from pathlib import Path
from PIL import Image,ImageDraw
import json
r=Path.cwd();rows=[]
for n,x,y,w,h in [('mayo_machine',64,64,16,32),('cheese_press',48,64,16,32),('preserves_jar',16,64,16,32),('loom',32,96,16,32)]:rows.append([n,'Craftables.png',[x,y,w,h]])
for theme in ['mine','mine_dark','mine_dangerous','mine_dark_dangerous']:
 for n,rect in [('floor',[128,160,16,16]),('wall',[80,80,16,16]),('edge',[80,64,16,16]),('corner',[64,64,16,16]),('stairs',[16,32,16,16]),('entry',[64,0,48,64]),('decor',[208,224,16,16])]:rows.append([theme+'_'+n,theme+'.png',rect])
rows.append(['sword','Weapons.png',[0,0,16,16]])
for n,rects in [('slime',[[224+i*32,0,32,32] for i in range(4)]),('fly',[[72+i*16,288,16,16] for i in range(4)]),('skeleton',[[296+i*16,600,16,32] for i in range(4)])]:
 for i,rect in enumerate(rects):rows.append([n+str(i),'Monsters.png',rect])
obj='Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png'
for n,x,y in [('copper_ore',128,352),('iron_ore',192,352),('crystal',80,32)]:rows.append([n,obj,[x,y,16,16]])
d=r/'Assets/Docs/Step23';o=Image.new('RGB',(800,((len(rows)+7)//8)*110),(35,45,43));dr=ImageDraw.Draw(o)
for i,(n,src,rect) in enumerate(rows):
 im=Image.open(r/'Assets/素材'/src).convert('RGBA');x,y,w,h=rect;im=im.crop((x,y,x+w,y+h));im.thumbnail((56,72),Image.Resampling.NEAREST);scale=min(3,72//im.height);im=im.resize((im.width*scale,im.height*scale),Image.Resampling.NEAREST);px=i%8*100;py=i//8*110;o.paste(im,(px,py),im);dr.text((px,py+80),n,fill='white')
o.save(d/'MINE_ASSET_PREVIEW.png');(r/'Tools/Step23/assets.json').write_text(json.dumps(rows,indent=2));print(len(rows))
