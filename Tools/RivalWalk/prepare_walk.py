"""Extract Rival's left female walk cells; preserve existing sprite GUIDs and clips."""
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np,json,hashlib,shutil
r=Path.cwd();logs=r/'Logs/RivalWalk';logs.mkdir(parents=True,exist_ok=True);baseline=logs/'Baseline.json'
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
if not baseline.exists():
 b={p.relative_to(r).as_posix():h(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (r/folder).rglob('*') if p.is_file()}
 baseline.write_text(json.dumps(b,ensure_ascii=False,indent=2),encoding='utf-8')
 for p in list((r/'Assets/Art/Characters/Step17').glob('Walk_*.png'))+[r/'README.md',r/'Assets/Docs/Step17/README.md',r/'Assets/Docs/Step17/ANIMATION_MAP_STEP17.md']:
  dest=logs/'Before'/p.relative_to(r);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
source=r/'Assets/素材/Rival.png';im=Image.open(source).convert('RGBA');a=np.array(im)
assert im.size==(512,640)
assert np.array_equal(a,np.repeat(np.repeat(a[::4,::4],4,axis=0),4,axis=1)), 'Source is no longer exact4x pixel art'
doc=r/'Assets/Docs/RivalWalk';doc.mkdir(parents=True,exist_ok=True);records=[]
preview=Image.new('RGB',(1000,4*285),(22,36,32));draw=ImageDraw.Draw(preview)
for row,direction in enumerate(['Down','Right','Up','Left']):
 for index in range(4):
  box=(index*64,row*128,(index+1)*64,(row+1)*128);cell=im.crop(box)
  # Original logical pixels are exact4x blocks. Losslessly recover16x32, then enlarge11x.
  # 23px standing body ->253px, close to the previous260px, with a fixed foot anchor.
  cell=cell.resize((16,32),Image.Resampling.NEAREST).resize((176,352),Image.Resampling.NEAREST)
  canvas=Image.new('RGBA',(640,640));canvas.alpha_composite(cell,(232,128))
  name=f'Walk_{direction}_{index}';path=r/f'Assets/Art/Characters/Step17/{name}.png';canvas.save(path)
  records.append(dict(sprite=name,source='Assets/素材/Rival.png',sourceSHA256=h(source),sourceRectTopLeft=[box[0],box[1],64,128],sourceFootTopLeft=[box[0]+32,box[1]+128],scale=2.75,output=[640,640],ppu=180,pivot=[.5,.25],outputSHA256=h(path)))
  x=165+index*205;y=row*285;thumb=canvas.crop((200,180,440,500));thumb.thumbnail((205,260),Image.Resampling.NEAREST)
  preview.paste(thumb,(x,y+10),thumb);draw.text((x+75,y+270),str(index),fill=(235,196,115))
  if index==0:draw.text((12,y+130),direction,fill=(235,196,115))
preview.save(doc/'Rival-Walk-Frames.png')
sequence=[]
for index in range(4):
 out=Image.new('RGB',(4*240,350),(22,36,32));draw=ImageDraw.Draw(out)
 for n,direction in enumerate(['Down','Right','Up','Left']):
  frame=Image.open(r/f'Assets/Art/Characters/Step17/Walk_{direction}_{index}.png').crop((200,180,440,500))
  out.paste(frame,(n*240,25),frame);draw.text((n*240+12,5),f'{direction} / {index}',fill=(235,196,115));draw.line((n*240,325,n*240+239,325),fill=(95,128,115))
 sequence.append(out)
sequence[0].save(doc/'Rival-Walk.gif',save_all=True,append_images=sequence[1:],duration=125,loop=0,disposal=2)
(r/'Tools/RivalWalk/walk_map.json').write_text(json.dumps(records,ensure_ascii=False,indent=2),encoding='utf-8')
lines=['# Rival 行走替换','','仅用Rival.png左侧前四列/前四行女角色，源512×640 RGBA、4倍像素图。行顺序下/右/上/左，第五行表情与右侧男角色未使用。无重绘、补帧或AI。','', '保持原16个Walk PNG路径和meta身份；4 Walk Clip、4 Idle Clip及整个Controller不改。Walk8fps，0→1→2→3循环；Idle引用各方向0帧。工具/钓鱼160张帧与全部Clip、场景、玩家Transform/Collider/PPU均不改。','', '先无损还原16×32逻辑像素，再Nearest11倍→176×352，等价源图×2.75；统一放640×640透明画布(232,128)，脚底源(32,128)对齐输出左上(320,480)，Unity Pivot(320,160)，180PPU。源身体23逻辑像素→253px，约1.406世界单位；同一倍率保留原图自然的头部起伏，脚底不漂移。','', '![四方向正式帧](Rival-Walk-Frames.png)','','![8fps序列](Rival-Walk.gif)','','|正式Sprite|源左上(x,y,w,h)|','|---|---|']
lines += [f'|{f["sprite"]}|{f["sourceRectTopLeft"]}|' for f in records]
lines += ['','机器可读坐标/输入输出SHA：根目录Tools/RivalWalk/walk_map.json。旧16张帧备份于Logs/RivalWalk/Before。Step17原映射/预览是上一次交付的历史快照，本次行走以此文档为准。重新执行Step17全量美术切片会还原其旧Walk；如需重做应最后运行Tools/RivalWalk/prepare_walk.py。','', '验证结果在VALIDATION.md；工具和钓鱼由现有回归验证并另外对全部既有资产做SHA保护审计。人工试玩/听感：NOT TESTED。']
(doc/'README.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
for name in ['README.md','ANIMATION_MAP_STEP17.md']:
 p=r/'Assets/Docs/Step17'/name;note='\n\n> 2026-10-25 后续行走调整：当前16张Walk帧已改用Rival.png左侧女角色；工具/钓鱼不变。本页原行走映射与旧预览作为Step17历史记录，当前坐标及短序列见 [Rival行走](../RivalWalk/README.md)。\n'
 if '后续行走调整' not in p.read_text(encoding='utf-8'):p.write_text(p.read_text(encoding='utf-8')+note,encoding='utf-8')
p=r/'README.md'
if '## Rival 行走调整' not in p.read_text(encoding='utf-8'):
 with p.open('a',encoding='utf-8') as f:f.write('\n\n## Rival 行走调整\n\n玩家四向Walk/自然Idle使用Rival.png左侧女角色，原四工具和钓鱼保持。帧坐标、预览、脚底与验证见[Rival行走说明](Assets/Docs/RivalWalk/README.md)。\n')
print('Updated16 Walk PNGs; original meta/clip/controller/source unchanged')
