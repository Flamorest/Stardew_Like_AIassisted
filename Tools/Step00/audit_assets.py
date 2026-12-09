"""Read-only PNG audit and selected-slice contact sheet. Requires Pillow.

Run from the project root: python Tools/Step00/audit_assets.py
The same slices.json is consumed by Unity; source PNGs are never rewritten.
"""
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Assets/素材"
DOCS = ROOT / "Assets/Docs/Step00"
DOCS.mkdir(parents=True, exist_ok=True)
catalog = json.loads((ROOT / "Assets/Editor/Step00/slices.json").read_text(encoding="utf-8"))
inventory = []
for path in sorted(SOURCES.glob("*.png")):
    with Image.open(path) as image:
        alpha = image.convert("RGBA").getchannel("A").getextrema()
        inventory.append(dict(file=path.name, width=image.width, height=image.height,
                              mode=image.mode, alpha_range=alpha,
                              sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
(DOCS / "SOURCE_INVENTORY.json").write_text(json.dumps(inventory, ensure_ascii=False, indent=2), encoding="utf-8")

rows = []
entries = []
for sheet in catalog["sheets"]:
    image = Image.open(SOURCES / sheet["file"]).convert("RGBA")
    for s in sheet["slices"]:
        x, y, w, h = (s[k] for k in ("x", "y", "w", "h"))
        assert 0 <= x < x + w <= image.width and 0 <= y < y + h <= image.height, s["name"]
        crop = image.crop((x, y, x + w, y + h))
        assert crop.getbbox(), "Empty slice: " + s["name"]
        entries.append((s, sheet, crop))
        status = "坐标/透明边界静态检查通过；见切片预览"
        if "Candidate" in s["name"] or s["name"] == "Item_Example":
            status += "；物种/物品语义待确认"
        rows.append(f'| `{s["name"]}` | {sheet["file"]} | {x},{y},{w},{h} | {sheet["ppu"]} | '
                    f'{s["pivotX"]:.4f},{s["pivotY"]:.4f} | {s["use"]} | {status} |')

preview = Image.new("RGB", (1000, ((len(entries) + 4) // 5) * 220), "#526e74")
draw = ImageDraw.Draw(preview)
for i, (s, sheet, crop) in enumerate(entries):
    x, y = i % 5 * 200, i // 5 * 220
    # Match world size before scaling: Rival is pre-enlarged 4x in the original file.
    unit_scale = 16 / sheet["ppu"]
    scale = min(4 * unit_scale, 180 / crop.width, 170 / crop.height)
    scaled = crop.resize((max(1, round(crop.width * scale)), max(1, round(crop.height * scale))), Image.Resampling.NEAREST)
    preview.paste(scaled, (x + 10, y + 25), scaled)
    draw.text((x + 5, y + 3), s["name"], fill="white")
    draw.text((x + 5, y + 198), f'{s["x"]},{s["y"]} {s["w"]}x{s["h"]}', fill="#d5e8d7")
preview.save(DOCS / "SlicePreview.png")
header = """# Step 00 素材清单

原始图片保持不变；完整尺寸、透明通道和 SHA-256 见 `SOURCE_INVENTORY.json`。切片唯一数据源为 `Assets/Editor/Step00/slices.json`，坐标采用 **左上角像素原点**，Unity 工具会转换到左下角；Pivot 为 Unity 归一化坐标。16px = 1 Unity 单位；Rival 源图已放大四倍，因此专用 64 PPU，禁止再缩放 Transform。

`SlicePreview.png` 为源图裁切联系表；Unity 实际导入/渲染检查另见 `VALIDATION.md`（若文件不存在则尚未执行）。建筑、角色、树使用完整多格切片；只对选用的地面格使用 16×16，未对所有图片统一网格切片。树和建筑 Pivot 在根部/地基，碰撞只覆盖底部。

| 名称 | 源文件 | x,y,w,h | PPU | Pivot x,y | 用途 | 静态核对状态 |
|---|---|---|---|---|---|---|
"""
footer = """

## 缺失与保留

- `Dirt (Hoed).png` 实际不存在。农田使用普通泥土色留白，不把任何冷色格认定为湿耕地；干/湿耕地数据等 Step 04 有可靠素材再补。
- 防风草、南瓜已按图形选取；草莓/蓝莓候选保留明确 Candidate 命名，尚未建立物品种类数据。Step 01/04 先确认联系表再绑定物品语义。
- Jas B 使用图集已有蓝帽造型，与紫色蝴蝶结 A 区别；未运行季节切换。
- 春季映射：Outdoors / Beach / Pelican Town 的 Summer、Fall、Winter 均实际存在且尺寸各自与春季一致。只记录同坐标替换的候选关系，未导入未使用季节切片；季节纹理内容和透明边界须逐项复核。
- `Fruit Trees.png`、`Clock.png`、`1.png` 保留原文件，本步不放 HUD、UI 或果树。
- 道路转角、旋转水线和建筑完整性应结合 Unity 的 Farm/Beach/Overview 预览及实际 Game 窗口复核。
"""
(DOCS / "ASSET_MANIFEST.md").write_text(header + "\n".join(rows) + footer, encoding="utf-8")
print(f"Audited {len(inventory)} sources, {len(entries)} nonempty in-bounds slices; source PNGs unchanged.")
