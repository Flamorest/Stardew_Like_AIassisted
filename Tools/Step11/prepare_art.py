"""Crop only inspected 16x32 walk cells; source images/metas and Step10 portraits stay intact."""
from pathlib import Path
from PIL import Image,ImageDraw
import hashlib,json

root=Path.cwd();art=root/'Assets/Art/NPC/Step11';docs=root/'Assets/Docs/Step11';docs.mkdir(parents=True,exist_ok=True)
directions=[('Down',0),('Right',32),('Up',64),('Left',96)]
people=[('Grandpa','Lewis',0),('Grandma','Marnie',0),('GranddaughterA','Jas',0),('GranddaughterB','Jas',192)]
preview=Image.new('RGBA',(1040,16*112+48),(30,43,41,255));draw=ImageDraw.Draw(preview);draw.text((16,12),'Step11 / actual source pixels / 16x32, 16 PPU, pivot(8,0), 7 FPS / no mirroring',fill='white')
rows=[];index=0
for person,sheet,base in people:
    source=root/'Assets/素材'/f'{sheet}.png';im=Image.open(source).convert('RGBA');dest=art/person;dest.mkdir(parents=True,exist_ok=True)
    for direction,y in directions:
        hashes=[];rects=[];bottoms=[]
        top=48+index*112;draw.text((16,top+8),f'{person} / {direction} / {sheet}.png',fill=(240,204,126,255))
        for f in range(4):
            x=base+f*16;crop=im.crop((x,y,x+16,y+32));crop.save(dest/f'{direction}_{f}.png')
            hashes.append(hashlib.sha256(crop.tobytes()).hexdigest());rects.append([x,y,16,32]);bottoms.append(crop.getbbox()[3])
            preview.alpha_composite(crop.resize((48,96),Image.Resampling.NEAREST),(400+f*144,top));draw.text((452+f*144,top+28),str(f),fill='white')
        draw.text((16,top+34),f'x={base},16*frame; y={y}; 4 frames ({len(set(hashes))} distinct)',fill='white')
        draw.text((16,top+54),f'alpha bottom rows (exclusive): {bottoms}',fill='white')
        rows.append(dict(npc=person,source=source.relative_to(root).as_posix(),direction=direction,rectsTopLeft=rects,frames=4,distinctFrames=len(set(hashes)),alphaBottoms=bottoms,sourceSHA256=hashlib.sha256(source.read_bytes()).hexdigest()))
        index+=1
preview.save(docs/'NPC_WALK_PREVIEW.png')
(root/'Assets/Editor/Step11').mkdir(parents=True,exist_ok=True)
(root/'Assets/Editor/Step11/animation_map.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
text=['# Step11 NPC行走映射','','先检查原图顶部四行小角色，未将表情、肖像、动作道具帧当Walk。4人分别使用Lewis、Marnie、Jas第一装扮与x192蓝帽装扮。没有镜像、重绘或改旧PNG/meta/Step10肖像。','','坐标均以原图左上为原点。每格16×32，PPU16，Pivot=(.5,0)即(8,0)，Scale1。Down/Right/Up/Left沿用工程方向0/1/2/3。每行4帧，Idle用第0帧；Walk以7FPS循环，Inspector可改。重复的休止姿态照原图保留；distinct为逐像素唯一帧数，不把重复帧冒充新绘制帧。','','|NPC|源图|方向|四帧矩形(x,y,w,h)|不同帧数|','|---|---|---|---|---|']
for row in rows:text.append(f'|{row["npc"]}|{Path(row["source"]).name}|{row["direction"]}|'+', '.join(str(tuple(v)) for v in row['rectsTopLeft'])+f'|{row["distinctFrames"]}|')
text+=['','64张派生PNG位于Assets/Art/NPC/Step11/{NPC}/{Direction}_{0..3}.png。原像素/原图SHA256/alpha底边详表在Assets/Editor/Step11/animation_map.json。可复现脚本Tools/Step11/prepare_art.py；[实际帧预览](NPC_WALK_PREVIEW.png)。','','使用NpcScheduleMover内的Sprite数组直接驱动原SpriteRenderer，不额外添加Animator/AnimationClip或第二套动画播放器。原场景Edit状态仍保留原NPC静态Sprite，Play时才逐帧换图。所有方向均有独立原图Walk相位，没有静态占位方向。两位孙女是项目设定，非素材作者原始双人物身份。','','原32像素格底边作共同脚底锚点，不按发饰/每帧Alpha包围盒重设Pivot。步伐源画在格内有细小摆动；不使用Transform上下抖动模拟走路。实际Game方向与脚底排序另在Play报告中验证；独立构建和连续人工观感未验证。']
(docs/'NPC_ANIMATION_MAP.md').write_text('\n'.join(text)+'\n',encoding='utf-8')
print(json.dumps([(r['npc'],r['direction'],r['distinctFrames'],r['alphaBottoms']) for r in rows]))
