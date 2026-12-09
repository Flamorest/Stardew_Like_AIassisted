"""Exact RGBA extraction + nearest-neighbour normalization; approved non-AI leg pixel translations."""
from pathlib import Path
from PIL import Image,ImageFilter,ImageChops,ImageDraw
import numpy as np,json,hashlib
from components import components,bounds
r=Path.cwd();out=r/'Assets/Art/Characters/Step17';out.mkdir(parents=True,exist_ok=True);doc=r/'Assets/Docs/Step17';doc.mkdir(exist_ok=True)
specs=[('Walk','行走'),('Axe','斧头'),('Pickaxe','镐子'),('Hoe','锄头'),('WateringCan','水壶'),('Casting','钓鱼_起钩'),('Waiting','钓鱼_中'),('Reeling','钓鱼_拉扯中'),('Catch','钓鱼_钓起')]
directions=['Down','Left','Right','Up'];canvas_size=640;foot_target=(320,480);frames=[];sheets=[]
detected=json.loads((r/'Logs/Step17-SourceScan/frames.json').read_text(encoding='utf-8'))
preview=Image.new('RGB',(1100,36*142),'#243b37');draw=ImageDraw.Draw(preview)
for ai,(action,source) in enumerate(specs):
 path=r/'Assets/素材'/(source+'.png');im=Image.open(path).convert('RGBA');arr=np.array(im);flat=arr.reshape(-1,4).astype(int);groups=components(im)
 records=[f.copy() for f in detected if f['action']==action];large=[]
 for f in records:
  g=next(g for g in groups if len(g)==f['area'] and list(bounds(g,im.width))==f['bounds']);large.append(g)
  colors=flat[g];gold=(colors[:,0]>90)&(colors[:,1]>60)&(colors[:,1]>colors[:,2]*1.25)&(colors[:,0]>colors[:,1]*1.08)
  ys=np.array(g)[gold]//im.width;counts=np.bincount(ys,minlength=im.height);dense=np.flatnonzero(counts>=max(12,counts.max()*.25));f['hairTop']=int(dense.min())
 # One scale per whole sheet; crouching/arm poses never get independently stretched.
 body_heights=[f['foot'][1]-f['hairTop'] for f in records if f['index'] in (0,4)]
 scale=1 if action=='Walk' else 260/float(np.median(body_heights));sheets.append(dict(action=action,source=source+'.png',scale=scale,standingBodyHeights=body_heights))
 owners=[list(g) for g in large];main_ids={id(g) for g in large}
 for small in groups:
  if id(small) in main_ids:continue
  b=bounds(small,im.width);cx=(b[0]+b[2])/2;cy=(b[1]+b[3])/2
  distances=[max(f['bounds'][0]-cx,0,cx-f['bounds'][2])**2+max(f['bounds'][1]-cy,0,cy-f['bounds'][3])**2 for f in records]
  index=int(np.argmin(distances))
  if distances[index]<=120**2:owners[index].extend(small)
 for fi,(f,group) in enumerate(zip(records,owners)):
  mask=Image.new('L',im.size);data=np.zeros(im.width*im.height,dtype=np.uint8);data[group]=255;mask.frombytes(data.tobytes());mask=mask.filter(ImageFilter.MaxFilter(7))
  other=np.zeros(im.width*im.height,dtype=np.uint8)
  for j,g in enumerate(large):
   if j!=fi:other[g]=255
  exclusion=Image.fromarray(other.reshape(im.height,im.width)).filter(ImageFilter.MaxFilter(5));mask=ImageChops.subtract(mask,exclusion)
  extracted=im.copy();extracted.putalpha(ImageChops.multiply(im.getchannel('A'),mask));box=extracted.getbbox();crop=extracted.crop(box)
  foot_x,foot_y=f['foot'];edit=None
  if action=='Walk' and directions[f['row']] in ('Left','Right') and f['index'] in (0,2):
   # Below the skirt, move existing shin/boot fragments inward; no painted/generated pixels.
   split_y=foot_y-42;left=(box[0],split_y,foot_x,box[3]);right=(foot_x,split_y,box[2],box[3])
   lp=extracted.crop(left);rp=extracted.crop(right);lb=lp.getbbox();rb=rp.getbbox();assert lb and rb
   leg_l=lp.crop(lb);leg_r=rp.crop(rb)
   draw_crop=ImageDraw.Draw(crop);draw_crop.rectangle((0,split_y-box[1],crop.width,crop.height),fill=(0,0,0,0))
   # The source skirt has an opaque hem across the split: bbox-based packing would move nothing.
   # Translate both existing lower fragments18px toward the body centre; front fragment occludes back.
   lx=left[0]+lb[0]+18;rx=right[0]+rb[0]-18
   crop.alpha_composite(leg_l,(lx-box[0],split_y+lb[1]-box[1]));crop.alpha_composite(leg_r,(rx-box[0],split_y+rb[1]-box[1]))
   edit=dict(approved='User explicitly approved non-AI existing-pixel closed-leg frames',cutY=split_y,leftSource=[left[0]+lb[0],left[1]+lb[1],leg_l.width,leg_l.height],leftDeltaX=lx-(left[0]+lb[0]),rightSource=[right[0]+rb[0],right[1]+rb[1],leg_r.width,leg_r.height],rightDeltaX=rx-(right[0]+rb[0]))
  resized=crop.resize((round(crop.width*scale),round(crop.height*scale)),Image.Resampling.NEAREST)
  offset=(foot_target[0]-round((foot_x-box[0])*scale),foot_target[1]-round((foot_y-box[1])*scale))
  assert offset[0]>=0 and offset[1]>=0 and offset[0]+resized.width<=canvas_size and offset[1]+resized.height<=canvas_size,(action,f,offset,resized.size)
  canvas=Image.new('RGBA',(canvas_size,canvas_size));canvas.alpha_composite(resized,offset)
  direction=directions[f['row']];name=f'{action}_{direction}_{f["index"]}';canvas.save(out/(name+'.png'))
  hit=2 if action=='WateringCan' or direction=='Down' else 3
  if action in ['Walk','Casting','Waiting','Reeling','Catch']:hit=-1
  frames.append(dict(name=name,source='Assets/素材/'+source+'.png',direction=direction,index=f['index'],crop=[box[0],box[1],box[2]-box[0],box[3]-box[1]],sourceFoot=f['foot'],scale=scale,output=[640,640],ppu=180,pivot=[.5,.25],hitFrame=hit,hitTime=hit*.08 if hit>=0 else None,edit=edit,sourceSHA256=hashlib.sha256(path.read_bytes()).hexdigest(),outputSHA256=hashlib.sha256((out/(name+'.png')).read_bytes()).hexdigest()))
  thumb=canvas.resize((136,136),Image.Resampling.NEAREST);x=178+f['index']*180;y=(ai*4+f['row'])*142
  preview.paste(thumb,(x,y),thumb);draw.line((x,y+102,x+136,y+102),fill='#628577');draw.text((x+141,y+60),str(f['index']),fill='#e8bf6e')
  if f['index']==0:draw.text((7,y+58),action+' / '+direction,fill='#e8bf6e')
preview.save(doc/'ANIMATION_PREVIEW_STEP17.png')
(r/'Tools/Step17/animation_map.json').write_text(json.dumps(dict(canvas=[640,640],footTopLeft=foot_target,ppu=180,sheets=sheets,frames=frames),ensure_ascii=False,indent=2),encoding='utf-8')
lines=['# Step17 动画逐帧映射','','全部采用本次真实同名源文件，无旧Step03 Sprite引用。原PNG/meta原样保留。独立透明512×512，PPU180，Unity脚底Pivot(256,64)=(.5,.125)，源脚底经统一nearest-neighbour缩放平移至输出左上坐标(256,448)。身体约260px/180=1.44单位；玩家Transform/Collider不变。每张源图只用一种身体归一比例，蹲伏不被拉高。透明轮廓按连通体归属，附带鱼线/鱼/水花，保留RGBA及3px柔边，排除邻帧主体。','', 'Walk8fps四帧循环，Idle用0（左右0已补收腿）；工具12.5fps五帧、.4s结束；Down金属头/各向水壶第2帧(.16s)，其他斧镐锄第3帧(.24s)命中一次；Casting10fps五帧，Waiting5fps用1/2轻循环，Reeling8fps五帧（状态速率.65/1/1.35/1.8），Catch8.33fps五帧。全部state名称与下表name去掉末尾帧号一致。','', '用户已批准非AI补帧：Walk Left/Right的0、2帧仅将裙摆下42px内现有腿鞋片段向内平移，形成收→迈→收→另一迈的循环；不动原图、不AI重绘。精确片段坐标/平移在animation_map.json的edit字段。','', '源瑕疵：WateringCan Up2/3水花偏右而非前方；源行走与工具金发明度有差异，保留用户本次原色。钓起图示意蓝鱼仅动作，实际结果图标由九鱼配置决定。','', '|Sprite/帧|源PNG|左上x,y,w,h|脚底x,y|scale|命中帧|','|---|---|---|---|---|---|']
for f in frames:lines.append(f'|{f["name"]}|{f["source"]}|{f["crop"]}|{f["sourceFoot"]}|{f["scale"]:.6f}|{f["hitFrame"]}|')
(doc/'ANIMATION_MAP_STEP17.md').write_text(('\n'.join(lines)+'\n').replace('512×512','640×640').replace('脚底Pivot(256,64)=(.5,.125)','脚底Pivot(320,160)=(.5,.25)').replace('(256,448)','(320,480)'),encoding='utf-8')
print('Prepared',len(frames),'frames; sheets',[(s['action'],round(s['scale'],4)) for s in sheets])
