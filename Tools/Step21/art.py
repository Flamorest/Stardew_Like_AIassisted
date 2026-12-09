from pathlib import Path
from PIL import Image,ImageDraw
import json,sys
r=Path.cwd();d=r/'Assets/Docs/Step21';obj='Assets/素材/Harvested Crops, Seed Packets, Minerals, Food, Equipment & Misc. Objects.png'
spec=[('mayo_machine',80,224),('cheese_press',304,208),('preserves_jar',128,224),('loom',208,208),('mayonnaise',64,224),('cheese',0,224),('goat_cheese',16,224),('strawberry_jam',320,192),('blueberry_jam',288,192),('pickled_pumpkin',304,192),('pickled_parsnip',96,224),('cloth',32,224)]
rows=[(n,obj,[x,y,16,16]) for n,x,y in spec];preview=Image.new('RGB',(720,360),(35,48,45));dr=ImageDraw.Draw(preview)
for i,(name,source,rect) in enumerate(rows):
 x,y,w,h=rect;im=Image.open(r/source).convert('RGBA').crop((x,y,x+w,y+h));col=i%4;row=i//4;large=im.resize((64,64),Image.Resampling.NEAREST);preview.paste(large,(col*180+40,row*120+5),large);dr.text((col*180+5,row*120+80),name,fill='white')
 if '--generate' in sys.argv:
  art=r/'Assets/Art/Processing/Step21';art.mkdir(parents=True,exist_ok=True);im.save(art/(name+'.png'))
preview.save(d/'PROCESSING_ASSET_PREVIEW.png');(r/'Tools/Step21/assets.json').write_text(json.dumps(rows,indent=2))
(d/'PROCESSING_ASSET_MAP.md').write_text('# 加工素材映射\n\n源：'+obj+'；均左上坐标，16×16，PPU16、Point、无压缩/Mipmap。机器脚底Pivot(.5,0)，产品(.5,.5)。机器1/3为器具/桶替代，2为木构件加奶酪标识，4为木架加布标识；不声称找到专用压榨机/织布机。果酱/腌制品沿用相近瓶罐替代，ID/名称/售价独立。奶酪、紫色奶酪、布、淡色酱瓶已目视核对，原料直接引用旧图。\n\n|编号/用途|裁切(x,y,w,h)|替代|\n|---|---|---|\n'+''.join(f'|{i+1} {n}|{rect}|'+('是' if i<4 or 7<=i<=10 else '食品图标')+'|\n' for i,(n,_,rect) in enumerate(rows)),encoding='utf-8')
