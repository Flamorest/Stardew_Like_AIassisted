from pathlib import Path
from PIL import Image,ImageDraw
import json,hashlib,sys
r=Path.cwd();d=r/'Assets/Docs/Step20';art=r/'Assets/Art/Animals/Step20';formal='--generate' in sys.argv
if formal:art.mkdir(parents=True,exist_ok=True)
records=[];frames=[]
animals=[('chick','Chick (Brown)',16),('chicken','Chicken (Brown)',16),('cow_brown','Cow (Brown)',32),('cow_white','Cow (White)',32),('lamb','Sheep (Baby)',32),('sheep','Sheep',32),('sheared','Sheep (Sheared)',32),('kid','Goat (Baby)',32),('goat','Goat',32)]
def cut(name,src,rect,pivot=(.5,.125),flip=False):
 p=r/'Assets/素材'/src;im=Image.open(p).convert('RGBA');x,y,w,h=rect;v=im.crop((x,y,x+w,y+h));assert v.getbbox(),name
 record=dict(name=name,source='Assets/素材/'+src,rectTopLeft=rect,size=[w,h],ppu=16,pivot=list(pivot),flipX=flip,alphaBounds=v.getbbox(),sourceSHA256=hashlib.sha256(p.read_bytes()).hexdigest());records.append(record)
 if formal:v.save(art/(name+'.png'))
 return v
for key,src,size in animals:
 for direction,row in [('Down',0),('Right',1),('Up',2),('Left',3 if size==16 else 1)]:
  for col in range(4):
   name=f'{key}_{direction}_{col}';v=cut(name,src+'.png',[col*size,row*size,size,size],flip=direction=='Left' and size==32);frames.append((key,direction,col,v))
v=Image.new('RGB',(1050,len(animals)*150),'#45535e');draw=ImageDraw.Draw(v)
for j,(key,src,size) in enumerate(animals):
 draw.text((3,j*150+3),f'{key}: {src}.png / {size}px / PPU16 / pivot(.5,.125)',fill='white')
 for k,dr in enumerate(['Down','Right','Up','Left']):
  draw.text((k*260,j*150+22),dr+(' (flip right)' if dr=='Left' and size==32 else ''),fill='white')
  for col in range(4):
   frame=next(t[3] for t in frames if t[:3]==(key,dr,col));frame=frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if dr=='Left' and size==32 else frame
   frame=frame.resize((size*(2 if size==32 else 3),size*(2 if size==32 else 3)),Image.Resampling.NEAREST);v.paste(frame,(k*260+col*64,j*150+44),frame)
v.save(d/'ANIMAL_SPRITE_PREVIEW.png')
sheet='Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png'
products=[('egg_white',[128,112,16,16]),('egg_brown',[192,112,16,16]),('cow_milk',[256,112,16,16]),('goat_milk',[64,288,16,16]),('wool',[128,288,16,16]),('hay',[352,160,16,16])]
v=Image.new('RGB',(720,140),'#45535e');draw=ImageDraw.Draw(v)
for i,(name,rect) in enumerate(products):
 c=cut(name,sheet,rect,(.5,.5));c=c.resize((64,64),Image.Resampling.NEAREST);v.paste(c,(i*120,25),c);draw.text((i*120,3),name,fill='white');draw.text((i*120,99),str(rect[:2]),fill='white')
v.save(d/'ANIMAL_PRODUCT_PREVIEW.png')
v=Image.new('RGB',(800,360),'#45535e');draw=ImageDraw.Draw(v)
for i,(name,src,rect) in enumerate([('CoopExterior','Farm Buildings.png',[0,128,96,112]),('BarnExterior','Farm Buildings.png',[0,0,112,108]),('Trough','Coop.png',[16,280,32,24])]):
 c=cut(name,src,rect,(.5,0));draw.text((i*200,3),name,fill='white');v.paste(c.resize((c.width*2,c.height*2),Image.Resampling.NEAREST),(i*200,25),c.resize((c.width*2,c.height*2),Image.Resampling.NEAREST))
v.save(d/'BUILDING_PREVIEW.png')
mapping=['# Step20 exact source map','', 'Coordinates are top-left pixels. Existing PNGs are never modified. All sprites Point / no compression / no mipmap / PPU16.','', 'Animal rows: 16px Down0/Right1/Up2/Left3, four original frames each. 32px Down0/Right1/Up2; Left explicitly flips the Right row because no independent left walk row exists. Extra rows4+ are not used. Pivot (.5,.125) means foot reference14/28px from top. No generated interpolation or scaled calf substitute.','', 'Product sheet arrived during audit after user supplied it. Confirmed cow_milk(256,112) is the plain M milk bottle, not the G goat bottle(64,288). hay(352,160) is the tied yellow hay bundle. No placeholder icons used.','', '|Sprite|Source|Rect top-left|Pivot|Flip|','|---|---|---|---|---|']
for a in records:mapping.append(f"|{a['name']}|{a['source']}|{a['rectTopLeft']}|{a['pivot']}|{a['flipX']}|")
(d/'ANIMAL_ASSET_MAP.md').write_text('\n'.join(mapping),encoding='utf-8');(r/'Tools/Step20/assets.json').write_text(json.dumps(records,indent=2))
print('PREVIEW' if not formal else 'GENERATED',len(records))
