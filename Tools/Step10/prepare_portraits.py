"""Exact non-destructive portrait crops; run from the Unity project root with Pillow."""
from pathlib import Path
from PIL import Image

root=Path.cwd()
dest=root/'Assets/Art/NPC/Step10'
dest.mkdir(parents=True,exist_ok=True)
for name,sheet,x,y in [('Grandpa','Lewis',64,64),('Grandma','Marnie',64,96),('GranddaughterA','Jas',64,32),('GranddaughterB','Jas',256,32)]:
    Image.open(root/'Assets/素材'/f'{sheet}.png').crop((x,y,x+64,y+64)).save(dest/f'{name}.png')
