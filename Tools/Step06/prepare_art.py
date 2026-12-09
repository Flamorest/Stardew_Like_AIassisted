"""Non-destructive Step06 slices. Run from project root with Pillow installed."""
from pathlib import Path
from PIL import Image, ImageDraw
import json

ROOT = Path.cwd()
SOURCE = ROOT / 'Assets/素材'
ART = ROOT / 'Assets/Art/Farming'
DOC = ROOT / 'Assets/Docs/Step06'
ART.mkdir(parents=True, exist_ok=True)
DOC.mkdir(parents=True, exist_ok=True)
crops = Image.open(SOURCE / 'Crops.png').convert('RGBA')
soil = Image.open(SOURCE / 'Dirt (Hoed).png').convert('RGBA')
assert crops.size == (256, 832) and soil.size == (192, 192)
# Last frame of berry rows is the fruitless regrowth plant, not a growth stage.
ROWS = [('parsnip', 0, 0, 6, 3), ('strawberry', 0, 576, 7, 1),
        ('blueberry', 128, 128, 7, 4), ('pumpkin', 0, 288, 7, 3)]
manifest = []
preview = Image.new('RGB', (1100, 4 * 240), '#252e39')
d = ImageDraw.Draw(preview)
mapping = ['# Step06 作物素材审查', '',
    '已查看真实 RGBA 原图。坐标均从 PNG 左上角起算；所有原 PNG/.meta 不修改。',
    '图集未带物种文字。防风草（根）、蓝莓（蓝果）、南瓜（橙色大果）视觉对应较强；草莓红果灌木仍为候选，不能视为作者标签确认。', '',
    '每张派生阶段图保留完整 16×32 透明画布，16 PPU、Point、无压缩。根 Pivot 对齐 cell 中心；高植株不裁半格。', '',
    '| 作物 | 顺序/用途 | Crops.png (x,y,w,h) | Sprite / 派生 PNG | Pivot 像素（左下原点） | 核对 |',
    '|---|---|---|---|---|---|']
for row, (name, x, y, count, foot) in enumerate(ROWS):
    d.text((12, row * 240 + 8), f'{name} 16x32 | pivot (8,{foot}) | ' + ('CANDIDATE species' if name == 'strawberry' else 'visual match'), fill='white')
    total = count + (name in ('strawberry', 'blueberry'))
    for i in range(total):
        role = 'regrow' if i == count else str(i)
        filename = f'{name}_{role}'
        rect = (x + i * 16, y, 16, 32)
        frame = crops.crop((rect[0], y, rect[0]+16, y+32))
        frame.save(ART / (filename + '.png'))
        manifest.append(dict(name=filename, pivotY=foot/32))
        bx = 12 + i * 134; by = row*240+34
        tile = Image.new('RGBA', frame.size, '#5b6570'); tile.alpha_composite(frame)
        preview.paste(tile.convert('RGB').resize((96,192),Image.Resampling.NEAREST),(bx,by))
        d.line((bx,by+(32-foot)*6,bx+95,by+(32-foot)*6),fill='#f2d78d')
        d.text((bx,by+194),role,fill='white')
        mapping.append(f'| {name} | {"收获后无果植株" if role=="regrow" else i} | `{rect}` | `{filename}` | `(8,{foot})` | {"草莓候选/待核对" if name=="strawberry" else "完整轮廓与果色已目视核对；名称推断"} |')
    # Seeds from the actual first seed cluster, not a pretend packet image.
    if name != 'parsnip':
        crops.crop((x,y+16,x+16,y+32)).save(ART / (name+'_seed_icon.png'))
        manifest.append(dict(name=name+'_seed_icon',pivotY=.5))
        # Explicit plant placeholders: dedicated harvested-item atlas is absent.
        crops.crop((x+(count-1)*16,y,x+count*16,y+32)).save(ART / (name+'_produce_placeholder.png'))
        manifest.append(dict(name=name+'_produce_placeholder',pivotY=.5))
preview.save(DOC / 'CropSlicePreview.png')
mapping += ['', '## 物品图标与可信度', '',
    '工程没有 Harvested Crops / Seed Packets 专用物品图集（实际扫描 Assets/素材）。因此不伪造“已确认”的独立收获物图标。', '',
    '| Item ID | 实际图标来源（左上坐标） | 状态 |', '|---|---|---|',
    '| parsnip_seed | 既有 Forage.png (130,184,26,32) | 保留混合种子占位及原 GUID/icon |',
    '| parsnip | 既有 Crops.png (80,16,16,16) | 保留成熟植株下半格占位及原 GUID/icon |']
for name,x,y,n,foot in ROWS:
    if name=='parsnip':continue
    mapping += [f'| {name}_seed | Crops.png ({x},{y+16},16,16)，`{name}_seed_icon` | 种子簇外观；无独立种子袋，物种推断 |',
                f'| {name} | Crops.png ({x+(n-1)*16},{y},16,32)，`{name}_produce_placeholder` | **成熟植株占位**，不是独立果实；显示名带 * |']
mapping += ['', '重复收获：stage 0…6 为初生→成熟；原列 7 仅用作无果 regrowSprite，绝不把它当成熟帧。成熟与再生均由运行数据判断。',
            '以后有可靠产物图标时只替换 ItemDefinition.icon，保持 id/GUID。草莓正式图像可以替换 stages，不改变农业逻辑。']
(DOC/'CROP_ASSET_MAP.md').write_text('\n'.join(mapping)+'\n',encoding='utf-8')
soil_preview=Image.new('RGB',(900,420),'#252e39');d=ImageDraw.Draw(soil_preview)
for i,(name,y) in enumerate([('Soil_Dry',16),('Soil_Wet',80)]):
    tile=soil.crop((32,y,48,y+16));assert tile.getextrema()[3]==(255,255)
    tile.save(ART/(name+'.png'));manifest.append(dict(name=name,pivotY=.5))
    d.text((i*450+12,10),f'{name}: source (32,{y},16,16) PPU16 pivot(8,8)',fill='white')
    grid=Image.new('RGBA',(48,48))
    for xx in range(3):
        for yy in range(3):grid.paste(tile,(xx*16,yy*16))
    soil_preview.paste(grid.convert('RGB').resize((336,336),Image.Resampling.NEAREST),(i*450+12,48))
soil_preview.save(DOC/'SoilSlicePreview.png')
(DOC/'SOIL_ASSET_MAP.md').write_text('''# Step06 土壤素材审查

真实文件 Dirt (Hoed).png 为 192×192 RGBA，九组 64×64 组合，不是九个单格 Tile。
已目视比较左上 (0,0,64,64) 暖棕区域与左中 (0,64,64,64) 深棕同形区域。
将两者在本游戏分别定义为干土与湿土；这是依据同形纹理/相对明暗作的用途选择，原图没有文字标签，不能声称作者语义已确认。蓝灰/白色未接入。

| 最终 Tile | 原图左上裁切 | PPU | Pivot | 用途 |
|---|---|---|---|---|
| Soil_Dry.asset / Soil_Dry.png | (32,16,16,16) | 16 | (8,8) | 左上组合内部完全不透明的中心纹理 |
| Soil_Wet.asset / Soil_Wet.png | (32,80,16,16) | 16 | (8,8) | 左中组合对应位置的深色中心纹理 |

两张均直接提取中心，不放大整个 64×64；不是重新画图，也不修改原 PNG/.meta。
SoilSlicePreview.png 已检查两组 3×3 连铺，48×48 像素完全不透明、相邻无空洞，干湿同尺寸同 Pivot 不跳位。
简单连续矩形纹理，外轮廓为方形；未实现边缘自动拼接。运行时在既有 Paths(-300) 上方以 -150 排序，低于角色/作物。
实际游戏内 3×3 干湿混合效果另见 Soil_DryWet_Play.png（只有真正运行后才生成）。
''',encoding='utf-8')
(ROOT/'Tools/Step06/art_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(f'Prepared {len(manifest)} derived sprites; original PNG/meta untouched.')
