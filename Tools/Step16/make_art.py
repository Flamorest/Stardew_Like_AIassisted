from pathlib import Path
from PIL import Image
import json
r=Path.cwd();out=r/'Assets/Art/Interiors/Step16';out.mkdir(parents=True,exist_ok=True)
source=r/'Assets/素材/Furniture.png';im=Image.open(source).convert('RGBA')
cuts={'GreenRug':[0,1392,64,48],'BlueRug':[96,1392,64,48]}
for name,(x,y,w,h) in cuts.items():im.crop((x,y,x+w,y+h)).save(out/(name+'.png'))
(r/'Tools/Step16/art_cuts.json').write_text(json.dumps(dict(source='Assets/素材/Furniture.png',cuts=cuts,pivot=[.5,.5],ppu=16,collider=None),indent=2))
print('Two RGBA rug crops, no scaling or repaint')
