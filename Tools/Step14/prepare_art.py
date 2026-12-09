"""Exact RGBA crops from inspected seasonal sheets; never modifies original art/importers."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,hashlib
r=Path.cwd();out=r/'Assets/Art/Seasons/Step14';out.mkdir(parents=True,exist_ok=True)
docs=r/'Assets/Docs/Step14';docs.mkdir(parents=True,exist_ok=True)
seasons=['Spring','Summer','Fall','Winter'];old=json.loads((r/'Assets/Editor/Step00/slices.json').read_text(encoding='utf-8'))
names=['Grass','GrassVariant','PathNW','PathN','PathNE','PathW','Path','PathE','PathSW','PathS','PathSE','Oak','OakStump','Pine','PineStump','Bush','Farmhouse','BeachHome','FishShop']
rows=[]
for name in names:
 sheet,cut=next((s,c) for s in old['sheets'] for c in s['slices'] if c['name']==name)
 row=dict(name=name,pivot=[cut['pivotX'],cut['pivotY']],tile=name in names[:11],variants=[])
 for i,season in enumerate(seasons):
  src=sheet['file'].replace('(Spring)',f'({season})');x,y,w,h=[cut[k] for k in ['x','y','w','h']];note='verified corresponding part'
  if name.startswith(('Oak','Pine')):
   # The winter strip is displaced six pixels in the 486px sheet: verified trunk and full crown.
   x+=[0,144,288,438][i]
   if name.startswith('Pine') and i==1:x=cut['x'];note='summer pine slot empty; retain the original spring pine/stump, no invented art'
  if name=='Bush':x=i*32
  path=f'Assets/Art/Seasons/Step14/{name}_{season}.png'
  source=r/'Assets/素材'/src;im=Image.open(source).convert('RGBA');crop=im.crop((x,y,x+w,y+h));crop.save(r/path)
  row['variants'].append(dict(season=season,source='Assets/素材/'+src,rect=[x,y,w,h],file=path,note=note,sourceSHA256=hashlib.sha256(source.read_bytes()).hexdigest()))
 rows.append(row)
(r/'Assets/Editor/Step14/cuts.json').write_text(json.dumps(dict(rows=rows),ensure_ascii=False,indent=2),encoding='utf-8')
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',15)
preview=Image.new('RGB',(1120,len(rows)*210+40),(54,62,66));d=ImageDraw.Draw(preview)
for i,s in enumerate(seasons):d.text((i*280+10,8),s,font=font,fill='white')
text='# Step14 四季精确素材映射\n\n先核对12张季节源图和 Trees/Bushes 原图，再逐件目视检查。下表为实际使用裁切，左上像素原点，右/下不含。所有76张派生图为源 RGBA 直接裁切，无重绘、无缩放、无去背景；PPU16、Point、无压缩、无Mipmap、FullRect，保留透明边缘。Pivot使用原Step00数值，脚底与原Sprite对齐；不改Transform、Collider或排序。无AI/占位素材。\n\n![四列实际切片预览](SEASONAL_PREVIEW.png)\n\n|原Sprite / Tile|季节|源图|左上(x,y,w,h)|Pivot|说明|\n|---|---|---|---|---|---|\n'
for j,row in enumerate(rows):
 for i,v in enumerate(row['variants']):
  crop=Image.open(r/v['file']);scale=min(2,170/crop.height,250/crop.width);crop=crop.resize((round(crop.width*scale),round(crop.height*scale)),Image.Resampling.NEAREST)
  xx=i*280+8;yy=40+j*210;d.text((xx,yy),row['name']+' '+str(tuple(v['rect'])),font=font,fill=(238,204,136));preview.paste(crop,(xx,yy+28),crop)
  text+=f"|{row['name']}|{v['season']}|{v['source']}|{tuple(v['rect'])}|{row['pivot']}|{v['note']}|\n"
text+='\n源图尺寸：四季Outdoors均656×1664，Beach均272×496，Pelican Town均512×1152；Trees486×1280、Bushes128×352。\n'
text+='\n实际接线：Ground / Paths 两张既有Tilemap中的11类地表Tile；原场景Oak/Pine及初始树桩、Bush、三栋建筑的显式SpriteRenderer引用。Tile颜色/变换/flags/格子坐标保持，农田上层干湿Tile与Crop不映射。所有Tile colliderType复制原Tile；原地形深水碰撞完全不改。树干原Collider为.75×.55、offset(0,.15)，倒树桩沿用资源系统.65×.5；初始桩不会被赋予第二个树桩阶段。Bush、房屋的原Collider和门站位均保留。\n\nTrees冬季完整48px树冠位于x438（不是x432）；冬季桩x470。四季树脚Pivot及透明高度不变。夏季松树对应栏为空，明确保留春季松树/桩；秋松与冬雪松有真实源变化。Bush同一行四个32px完整轮廓分别暗绿、花、黄绿、蓝绿。海水/浅水/Surf岸线/沙地/Board码头、Weed/石矿/礁石/箱/栅栏/告示牌未映射，保留原样，避免无根据的夏季海滩物件替换与海岸错位；未宣称全部源资源自动季节化。\n'
(docs/'SEASONAL_ASSET_MAP.md').write_text(text,encoding='utf-8');preview.save(docs/'SEASONAL_PREVIEW.png')
print('Prepared',len(rows)*4,'exact crops and four-column preview')
