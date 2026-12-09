from pathlib import Path
from PIL import Image,ImageDraw
import json
r=Path.cwd();out=r/'Assets/Art/Placement/Step18';out.mkdir(parents=True,exist_ok=True)
specs=[('stone_path','Stone Slabs','Walls & Floors.png',[192,640,16,16],[1,1],0,5,1,1),('wood_path','Wood Planks','Walls & Floors.png',[16,432,16,16],[1,1],0,5,1,0),('wood_fence','Wooden Fence','Outdoors (Spring).png',[128,224,16,32],[1,1],1,10,2,0),('flower_pot','Flower Pot','Furniture.png',[0,688,16,32],[1,1],1,15,2,1),('placed_chest','Storage Chest','Outdoors (Spring).png',[192,224,32,32],[1,1],1,30,6,1),('placed_workbench','Workbench','Outdoors (Spring).png',[192,224,32,32],[2,1],1,40,8,2),('wood_table','Wood Table','Furniture.png',[0,576,32,32],[2,1],1,30,4,0),('wood_chair','Wood Chair','Furniture.png',[0,0,16,32],[1,1],1,10,2,0),('sofa','Blue Sofa','Furniture.png',[0,208,48,32],[3,1],1,40,6,0),('bookshelf','Bookcase','Furniture.png',[80,640,32,48],[2,1],1,35,5,0),('rug','Green Rug','Furniture.png',[0,1392,64,48],[4,3],0,20,2,0),('indoor_plant','House Plant','Furniture.png',[0,688,16,32],[1,1],1,15,2,1)]
preview=Image.new('RGB',(960,3*220),(22,36,32));draw=ImageDraw.Draw(preview);rows=[]
for i,(id,title,source,rect,foot,kind,price,wood,stone) in enumerate(specs):
 im=Image.open(r/'Assets/素材'/source).convert('RGBA');x,y,w,h=rect;crop=im.crop((x,y,x+w,y+h));row=dict(id=id,title=title,source='Assets/素材/'+source,rect=rect,footprint=foot,kind=kind,price=price,wood=wood,stone=stone,scene='Farm' if i<6 else 'Farmhouse');rows.append(row)
 if i<2:crop.save(out/(id+'.png'))
 if id=='rug':
  for cy in range(3):
   for cx in range(4):crop.crop((cx*16,(2-cy)*16,cx*16+16,(3-cy)*16)).save(out/f'Rug_{cy*4+cx}.png')
 thumb=crop.resize((w*3,h*3),Image.Resampling.NEAREST);px=i%4*240;py=i//4*220;preview.paste(thumb,(px+20,py+25),thumb);draw.text((px+8,py+180),f'{i+1}. {title} {foot}',fill=(235,195,115))
preview.save(r/'Assets/Docs/Step18/PLACEMENT_ASSET_PREVIEW.png');(r/'Tools/Step18/assets.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
print('14 derived16px tiles; remaining icons reuse existing sprites')
