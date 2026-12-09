"""Offline source-pixel extraction; run from the project root with Pillow installed."""
from pathlib import Path
from PIL import Image, ImageFilter, ImageChops, ImageDraw
import json
import hashlib

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Assets/素材'
OUT = ROOT / 'Assets/Art/Characters/Step03'
DOC = ROOT / 'Assets/Docs/Step03'
OUT.mkdir(parents=True, exist_ok=True)
DOC.mkdir(parents=True, exist_ok=True)
SHEETS = [('Walk', '行走'), ('Axe', '斧头'), ('Pickaxe', '镐子'), ('Hoe', '锄头'), ('WateringCan', '水壶')]
DIRECTIONS = ['Down', 'Left', 'Right', 'Up']
# Inspected overrides: dark metal / water can resemble navy boots to a colour test.
FOOT_OVERRIDES = {
    'Hoe_Down_0': (194,322), 'Hoe_Down_2': (787,322), 'Hoe_Down_3': (1080,322),
    'Hoe_Up_0': (193,1198), 'Hoe_Up_3': (1080,1197),
    'WateringCan_Down_2': (768,322), 'WateringCan_Up_2': (768,1195),
    'WateringCan_Down_1': (482,322), 'WateringCan_Right_2': (774,899),
}


def components(image):
    w, h = image.size
    mask = bytearray(v > 64 for v in image.getchannel('A').get_flattened_data())
    groups = []
    for idx in range(w * h):
        if not mask[idx]:
            continue
        mask[idx] = 0
        queue, pixels = [idx], []
        while queue:
            p = queue.pop()
            pixels.append(p)
            x, y = p % w, p // w
            for k in (p-1 if x else -1, p+1 if x<w-1 else -1,
                      p-w if y else -1, p+w if y<h-1 else -1):
                if k >= 0 and mask[k]:
                    mask[k] = 0
                    queue.append(k)
        if len(pixels) > 3:
            groups.append(pixels)
    return groups


catalog = {'canvas': [384, 384], 'pivotPixels': [192, 344], 'ppu': 180, 'frames': [], 'icons': []}
preview = Image.new('RGB', (1200, 20 * 155), '#243732')
draw = ImageDraw.Draw(preview)
for sheet_index, (action, source) in enumerate(SHEETS):
    path = SOURCE / (source + '.png')
    image = Image.open(path).convert('RGBA')
    groups = components(image)
    large = [g for g in groups if len(g) > 500]
    assert len(large) == 16, (source, len(large))
    bounds = lambda g: (min(p % image.width for p in g), min(p // image.width for p in g),
                        max(p % image.width for p in g)+1, max(p // image.width for p in g)+1)
    # Classify by actual component centre, not equal-sized 4x4 rectangles.
    large.sort(key=lambda g: (round(((bounds(g)[1]+bounds(g)[3])/2-180)/290), bounds(g)[0]))
    for index, group in enumerate(large):
        row, frame = divmod(index, 4)
        direction = DIRECTIONS[row]
        box = bounds(group)
        # Include detached droplets near this character; never include a neighbouring main component.
        for small in groups:
            if len(small) > 500:
                continue
            b = bounds(small)
            cx, cy = (b[0]+b[2])/2, (b[1]+b[3])/2
            def distance_to_main(main):
                r = bounds(main)
                return max(r[0]-cx, 0, cx-r[2])**2 + max(r[1]-cy, 0, cy-r[3])**2
            owner = min(large, key=distance_to_main)
            if owner is large[index] and b[0] >= box[0]-12 and b[2] <= box[2]+12 and b[1] >= box[1]-12 and b[3] <= box[3]+12:
                group = group + small
        selection = Image.new('L', image.size)
        data = bytearray(image.width * image.height)
        for p in group:
            data[p] = 255
        selection.frombytes(bytes(data))
        # Retain original soft alpha around selected shapes. No black/chroma-key removal.
        selection = selection.filter(ImageFilter.MaxFilter(7))
        others = Image.new('L', image.size)
        other_data = bytearray(image.width * image.height)
        for other in large:
            if other is large[index]:
                continue
            for p in other:
                other_data[p] = 255
        others.frombytes(bytes(other_data))
        selection = ImageChops.subtract(selection, others.filter(ImageFilter.MaxFilter(5)))
        extracted = image.copy()
        extracted.putalpha(ImageChops.multiply(image.getchannel('A'), selection))
        crop = extracted.getbbox()
        boots = []
        rgba = image.load()
        for p in group:
            x, y = p % image.width, p // image.width
            r, g, b, a = rgba[x, y]
            if r < 65 and g < 95 and b > g*1.6 and b > r*1.5 and b > 25:
                boots.append((x, y))
        foot_y = max(y for x, y in boots)+1
        bottom = [x for x, y in boots if y >= foot_y-35]
        foot_x = round((min(bottom)+max(bottom))/2)
        name = f'{action}_{direction}_{frame}'
        foot_x, foot_y = FOOT_OVERRIDES.get(name, (foot_x, foot_y))
        canvas = Image.new('RGBA', (384, 384))
        offset = (192-foot_x, 344-foot_y)
        assert crop[0]+offset[0] >= 0 and crop[1]+offset[1] >= 0
        assert crop[2]+offset[0] <= 384 and crop[3]+offset[1] <= 384
        canvas.paste(extracted.crop(crop), (crop[0]+offset[0], crop[1]+offset[1]))
        canvas.save(OUT / (name+'.png'))
        spec = {'name': name, 'source': source+'.png', 'direction': direction, 'frame': frame,
                'crop': [crop[0], crop[1], crop[2]-crop[0], crop[3]-crop[1]],
                'sourceFoot': [foot_x, foot_y], 'hitFrame': 2 if action != 'Walk' else -1,
                'sourceSHA256': hashlib.sha256(path.read_bytes()).hexdigest()}
        catalog['frames'].append(spec)
        print(name, spec['crop'], spec['sourceFoot'])
        thumb = canvas.resize((145, 145), Image.Resampling.NEAREST)
        px, py = 200+frame*245, (sheet_index*4+row)*155
        preview.paste(thumb, (px, py), thumb)
        draw.line((px, py+130, px+145, py+130), fill='#527366')
        draw.text((px+152, py+50), str(frame), fill='#e8bf6e')
        if frame == 0:
            draw.text((8, py+55), action+' / '+direction, fill='#e8bf6e')
preview.save(DOC/'AnimationPreview.png')

icons = [('axe',36,158,10,18), ('pickaxe',32,92,16,20), ('hoe',35,29,13,19), ('watering_can',32,228,16,11)]
tool_image = Image.open(SOURCE/'Tools.png')
icon_preview = Image.new('RGB', (600, 430), '#243732')
draw = ImageDraw.Draw(icon_preview)
for i, (name,x,y,w,h) in enumerate(icons):
    crop = tool_image.crop((x,y,x+w,y+h))
    thumb = crop.resize((w*8,h*8),Image.Resampling.NEAREST)
    icon_preview.paste(thumb,(20+i*145,50),thumb)
    draw.text((10+i*145,220),name,fill='#e8bf6e')
    draw.text((10+i*145,245),f'{x},{y},{w},{h}',fill='white')
    catalog['icons'].append({'id':name,'x':x,'y':y,'w':w,'h':h})
draw.text((10,290),'Source: Tools.png; top-left pixel coordinates',fill='white')
draw.text((10,320),'Front icons approved by user on 2026-10-22',fill='white')
icon_preview.save(DOC/'ToolIconPreview.png')
(ROOT/'Assets/Editor/Step03').mkdir(parents=True,exist_ok=True)
(ROOT/'Assets/Editor/Step03/art_map.json').write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf-8')
lines=['# Step 03 Animation Map','',
       'Coordinates use original 1254x1254 PNG top-left pixels. Source PNGs are unchanged.',
       'Connected alpha shapes are selected before cropping so overlapping rectangle bounds do not import an adjacent character.',
       'Original RGBA is preserved inside the selection plus 3px edge; remote alpha speckles are excluded. Detached nearby droplets are included.',
       'All output: 384x384, 180 PPU, foot pivot (192,40) in Unity bottom-left coordinates = (0.5,0.104166667).',
       'Body height about 250–274px / 180 = 1.39–1.52 units (old player about 1.44). Transform scale remains 1.',
       'Source rows: Down, Left, Right, Up. Animator Direction: Down=0, Right=1, Up=2, Left=3.',
       'Walk: 0,1,2,3 at 8fps; Idle: frame 0. Tools: 0,1,2,3 at 12.5fps, hit at index 2 (0.16s), end 0.32s.',
       '', '| Output | Source | Crop x,y,w,h | Foot x,y |','|---|---|---|---|']
for f in catalog['frames']:
    lines.append(f"| {f['name']} | {f['source']} | {','.join(map(str,f['crop']))} | {','.join(map(str,f['sourceFoot']))} |")
lines += ['', '## Known source issues', '',
          '- Pickaxe / Left / frame 2: body/tool faces right despite the left-facing row. Retained exactly; refine this source frame later.',
          '- Axe / Up / frame 2 swings to the right side; WateringCan / Up / frame 2 splashes left rather than forward.',
          '- Body posture and hair silhouettes vary across sheets; feet are aligned but head/hair movement remains original.',
          '- Sources are high-resolution pixel-like illustrations with soft alpha fringes, not a native 16px sprite grid.',
          '', '## Tools.png icons', '',
          'User explicitly approved the third-column front icons and bottom-row third grey can on 2026-10-22.',
          'Production sprites are native slices in the original Tools.png; no resampling or source modification.',
          '', '| ID | x,y,w,h | Sprite |','|---|---|---|']
for i in catalog['icons']:
    lines.append(f"| {i['id']} | {i['x']},{i['y']},{i['w']},{i['h']} | ToolIcon_{i['id']} |")
(DOC/'ANIMATION_MAP.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
