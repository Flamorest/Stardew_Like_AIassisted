from pathlib import Path
from PIL import Image,ImageDraw
from components import components,bounds
import numpy as np,json
r=Path.cwd();out=r/'Logs/Step17-SourceScan';all=[]
for action,source in [('Walk','行走'),('Axe','斧头'),('Pickaxe','镐子'),('Hoe','锄头'),('WateringCan','水壶'),('Casting','钓鱼_起钩'),('Waiting','钓鱼_中'),('Reeling','钓鱼_拉扯中'),('Catch','钓鱼_钓起')]:
 im=Image.open(r/'Assets/素材'/(source+'.png')).convert('RGBA');pixels=np.array(im).reshape(-1,4).astype(int);groups=components(im);mains=[]
 for g in groups:
  if len(g)<2000:continue
  c=pixels[g];gold=(c[:,0]>90)&(c[:,1]>60)&(c[:,1]>c[:,2]*1.25)&(c[:,0]>c[:,1]*1.08)
  if gold.sum()<300:continue
  box=bounds(g,im.width)
  boot=(c[:,0]<65)&(c[:,1]<85)&(c[:,2]<140)&(c[:,2]>c[:,1]*1.3)&(c[:,2]>c[:,0]*1.4)
  positions=np.array(g)[boot];ys=positions//im.width;positions=positions[ys>(box[1]+(box[3]-box[1])*.65)]
  if len(positions)<20:continue
  # Use the dense bottom boot band, not isolated dark water/line pixels below it.
  ys=positions//im.width;counts=np.bincount(ys,minlength=im.height);dense=np.flatnonzero(counts>=max(5,counts.max()*.16));foot_y=int(dense.max()+1)
  xs=positions[(ys>=foot_y-20)&(ys<foot_y)]%im.width;foot_x=round((int(xs.min())+int(xs.max()))/2)
  mains.append(dict(group=g,bounds=box,foot=[foot_x,foot_y],area=len(g)))
 expected=16 if action=='Walk' else 20
 assert len(mains)==expected,(action,len(mains),[(m['bounds'],m['area']) for m in mains])
 mains.sort(key=lambda m:m['foot'][1]);rows=[sorted(mains[i:i+expected//4],key=lambda m:m['foot'][0]) for i in range(0,expected,expected//4)]
 preview=im.copy();draw=ImageDraw.Draw(preview)
 for row,frames in enumerate(rows):
  for index,m in enumerate(frames):
   draw.rectangle(m['bounds'],outline='red',width=2);x,y=m['foot'];draw.line((x-10,y,x+10,y),fill='lime',width=2);draw.text((m['bounds'][0],m['bounds'][1]),str(row)+'/'+str(index),fill='red')
   all.append(dict(action=action,source=source+'.png',row=row,index=index,bounds=m['bounds'],foot=m['foot'],area=m['area']))
 preview.thumbnail((1000,900),Image.Resampling.NEAREST);preview.save(out/(action+'-Analysis.png'))
 print(action,'bodies',len(mains),'body pixel heights',[m['foot'][1]-m['bounds'][1] for m in mains])
(out/'frames.json').write_text(json.dumps(all,ensure_ascii=False,indent=2),encoding='utf-8')
