from pathlib import Path
from PIL import Image,ImageDraw
import json
r=Path.cwd();out=r/'Assets/Art/Fishing/Step17';out.mkdir(parents=True,exist_ok=True);doc=r/'Assets/Docs/Step17'
specs=[('fish_sea_blue','Bluefin',24,0,'Sea',25,'Easy','Steady'),('fish_sea_silver','Silver Scale',192,0,'Sea',35,'Easy','Steady'),('fish_sea_gold','Golden Stripe',216,0,'Sea',45,'Medium','Endurance'),('fish_sea_orange','Orangefin',168,0,'Sea',60,'Medium','Sprint'),('fish_sea_red','Redtail',360,0,'Sea',80,'Hard','Sprint'),('fish_sea_purple','Violet Fish',384,0,'Sea',120,'Hard','Endurance'),('fish_fresh_brown','Brown Riverfish',144,0,'Freshwater',20,'Easy','Steady'),('fish_fresh_green','Green Streamfish',120,0,'Freshwater',35,'Medium','Sprint'),('fish_fresh_jade','Jadefin',168,96,'Freshwater',60,'Hard','Endurance')]
im=Image.open(r/'Assets/素材/Aquarium Fishes.png').convert('RGBA');records=[]
for id,name,x,y,region,price,difficulty,style in specs:
 region_im=im.crop((x,y,x+24,y+24));b=region_im.getbbox();box=(max(x,x+b[0]-1),max(y,y+b[1]-1),min(x+24,x+b[2]+1),min(y+24,y+b[3]+1));im.crop(box).save(out/(id+'.png'))
 records.append(dict(id=id,name=name,source='Assets/素材/Aquarium Fishes.png',crop=[box[0],box[1],box[2]-box[0],box[3]-box[1]],region=region,price=price,difficulty=difficulty,style=style))
rod=Image.open(r/'Assets/素材/tools2.png').convert('RGBA');rod.crop((128,0,144,16)).save(out/'fishing_rod.png');records.append(dict(id='fishing_rod',name='Wooden Rod',source='Assets/素材/tools2.png',crop=[128,0,16,16],price=100,region='None'))
preview=Image.new('RGB',(1000,330),'#243b37');draw=ImageDraw.Draw(preview)
for i,f in enumerate(records):
 icon=Image.open(out/(f['id']+'.png'));thumb=icon.resize((icon.width*5,icon.height*5),Image.Resampling.NEAREST);x=(i%5)*200;y=(i//5)*165
 preview.paste(thumb,(x+20,y+24),thumb);draw.text((x+8,y+108),f['id'],fill='#e8bf6e');draw.text((x+8,y+129),str(f['price'])+' G / '+f['region'],fill='white')
preview.save(doc/'FISH_ICON_PREVIEW.png');(r/'Tools/Step17/fish_map.json').write_text(json.dumps(records,indent=2))
lines=['# 九鱼与鱼竿素材映射','','均为原图RGBA精确裁切，无AI、无缩放/重绘。图集坐标左上原点，PPU16、Point、无压缩/无Mipmap、Pivot中心。源PNG/meta不修改。名称是游戏内暂名，并非可靠物种分类；游戏使用英文名以适配原LegacyRuntime字体。','', 'tools2顶部四种鱼竿的第一种原木/竹木色款为(128,0,16,16)，不选后续绿色/粉色/蓝色升级变体。九鱼来自普通横向鱼形，未用珊瑚、贝、海草或螃蟹。淡水池为中央原池塘，不新造河流。','', '![实际生产图标](FISH_ICON_PREVIEW.png)','','|Item ID|显示名|源|左上x,y,w,h|水域|价格G|难度/行为|','|---|---|---|---|---|---|---|']
for f in records:lines.append(f'|{f["id"]}|{f["name"]}|{f["source"]}|{f["crop"]}|{f["region"]}|{f["price"]}|{f.get("difficulty","")} / {f.get("style","")}|')
lines+=['','鱼maxStack99；竿maxStack1、ToolKind.FishingRod追加为5，旧0–4数值保留。原店追加竿100G买入（不回收）和九鱼只卖；旧16商品顺序/价格不变。SaveSystem.items扩为31，旧21原ID/SO保留，SaveData v1无新字段。', '', '复用Step16两个AudioSource：Cast→Water，Bite→Pickup，Caught→Success，Failed→Mine；均为此前原创WAV，不新增音频管理器或版权素材。世界浮漂为两段红/白像素LineRenderer和细鱼线，无复杂绳物理。']
(doc/'FISH_ASSET_MAP.md').write_text('\n'.join(lines)+'\n',encoding='utf-8');print('9 fish +1 wooden rod direct RGBA crops')
