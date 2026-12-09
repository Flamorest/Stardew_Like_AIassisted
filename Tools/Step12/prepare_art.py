from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,hashlib
r=Path.cwd();out=r/'Assets/Art/Interiors/Step12';out.mkdir(parents=True,exist_ok=True);docs=r/'Assets/Docs/Step12';ed=r/'Assets/Editor/Step12';ed.mkdir(parents=True,exist_ok=True)
# Exact top-left rectangles chosen after inspecting all four source sheets.
T='Town Interiors.png';F='Furniture.png';H='Farmhouse.png'
rows=[
('Floor',T,(128,112,16,16),'center','none','all'),
('WallUpper',T,(112,16,16,16),'center','wall tile','all'),
('WallBase',T,(112,48,16,16),'center','wall tile','all'),
('Trim',T,(64,96,16,16),'center','wall tile; side rotation +/-90','all'),
('Door',T,(16,96,32,16),'feet','trigger .3','all'),
('FarmBed',H,(96,0,32,48),'feet','1.7 x 2.5 at y1.3','farm'),
('FarmTable',H,(0,80,48,48),'feet','2.5 x 1.7 at y1','farm'),
('FarmBookcase',H,(64,32,32,48),'feet','1.7 x .8 at y.5','farm'),
('Stove',T,(48,1456,16,32),'feet','.9 x 1.4 at y.8','farm,family'),
('Sink',T,(64,1456,16,32),'feet','.9 x 1.4 at y.8','farm,family'),
('Cabinet',T,(32,1456,16,32),'feet','.9 x 1.4 at y.8','farm,family'),
('Fridge',T,(80,1440,16,48),'feet','.9 x 1.2 at y.7','family'),
('DoubleBed',F,(64,1024,48,64),'feet','2.7 x 3.4 at y1.8','family'),
('SingleBed',F,(0,1024,32,64),'feet','1.7 x 3.4 at y1.8','family'),
('Sofa',F,(0,208,48,32),'feet','2.7 x 1.2 at y.7','family'),
('Table',F,(0,576,32,32),'feet','1.8 x 1.2 at y.7','family'),
('DiningTable',F,(224,416,64,48),'feet','3.7 x 2 at y1.1','family'),
('Chair',F,(0,0,16,32),'feet','.8 x .7 at y.4','family'),
('Bookcase',F,(80,640,32,48),'feet','1.7 x .8 at y.5','family,shop'),
('Plant',F,(0,688,16,32),'feet','.65 x .65 at y.4','all'),
('Counter',T,(208,416,128,64),'feet','7.7 x 1.5 at y.8','shop'),
('Shelf',F,(80,640,32,48),'feet','1.7 x .8 at y.5','shop'),
('Goods',T,(416,416,32,48),'feet','1.7 x 1.5 at y.8','shop')]
manifest=[]
for name,src,rect,pivot,collider,rooms in rows:
 im=Image.open(r/'Assets/素材'/src).convert('RGBA');x,y,w,h=rect;crop=im.crop((x,y,x+w,y+h));crop.save(out/(name+'.png'))
 manifest.append(dict(name=name,source='Assets/素材/'+src,rect=list(rect),file=f'Assets/Art/Interiors/Step12/{name}.png',pivot=pivot,collider=collider,rooms=rooms,sourceSHA256=hashlib.sha256((r/'Assets/素材'/src).read_bytes()).hexdigest()))
(ed/'cuts.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf-8')
text='# Step12 最终 Sprite 裁切表\n\n原点均为原 PNG 左上，矩形右/下不含。所有 PNG 是直接 RGBA crop，无重绘/缩放/去背景。PPU16、Point、无压缩/无 Mipmap；center=(.5,.5)，feet=(.5,0)。矩形含原透明边缘。Collider 为世界单位，家具 feet 上方简化足迹；详情以 Scene Inspector 为准。\n\n|Sprite / 派生文件（Assets/Art/Interiors/Step12/）|原图|x,y,w,h|Pivot|Collider|场景|\n|---|---|---|---|---|---|\n'
for row in manifest:text+=f"|{row['name']}.png|{row['source']}|{row['rect']}|{row['pivot']}|{row['collider']}|{row['rooms']}|\n"
text+='\nPierre 全图及 P02/P03 仅参考货架间通道与北柜台，未裁作底图。Town T01/T02/T03、T05/T06/T07、T11 和 Furniture F01/F03/F05/F06/F07/F13、Farmhouse H02/H03 为实际选用子集；其他 ROI 已查看但未使用。孙女床选完整 F13 单人床（任务允许实际尺寸调整），不是 F02 的椅背/床架候选。洗漱间用独立 Sink，未杜撰浴室素材。\n'
(docs/'INTERIOR_SPRITE_CUTS.md').write_text(text,encoding='utf-8')
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
canvas=Image.new('RGB',(1280,((len(rows)+3)//4)*200+260),(45,55,57));d=ImageDraw.Draw(canvas)
for i,row in enumerate(manifest):
 x=(i%4)*320;y=(i//4)*200;d.text((x+8,y+8),f"{i+1:02} {row['name']} {tuple(row['rect'])}",font=font,fill=(235,203,125))
 crop=Image.open(r/row['file']);crop=crop.resize((crop.width*2,crop.height*2),Image.Resampling.NEAREST);canvas.paste(crop,(x+12,y+38),crop)
# Actual repeated floor / north two wall courses and trim, plus an explicit door gap.
y=((len(rows)+3)//4)*200;d.text((12,y+2),'Actual 16px repeated floor, two wall courses, trim and 32px door gap (x2)',font=font,fill='white')
for j in range(12):
 for k in range(6):
  n='WallUpper' if k==0 else 'WallBase' if k==1 else 'Trim' if k==5 and j not in (5,6) else 'Floor'
  im=Image.open(out/(n+'.png')).resize((32,32),Image.Resampling.NEAREST);canvas.paste(im,(12+j*32,y+30+k*32),im)
for j in (0,11):
 for k in range(2,5):
  im=Image.open(out/'Trim.png').rotate(-90 if j==0 else 90).resize((32,32),Image.Resampling.NEAREST);canvas.paste(im,(12+j*32,y+30+k*32),im)
im=Image.open(out/'Door.png').resize((64,32),Image.Resampling.NEAREST);canvas.paste(im,(12+5*32,y+30+5*32),im)
canvas.save(docs/'INTERIOR_ASSET_PREVIEW_STEP12.png')
print('Cropped',len(rows),'PNGs')
