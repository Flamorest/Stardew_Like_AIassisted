"""Original procedural mono PCM16 / 22050 Hz, deterministic seed 1616; no external audio."""
from pathlib import Path
import math,random,wave,struct
r=Path.cwd();out=r/'Assets/Audio/Step16';out.mkdir(parents=True,exist_ok=True)
rate=22050;rng=random.Random(1616)
specs={'Click':(.06,1000,.1),'Chop':(.17,120,.6),'Mine':(.2,650,.25),'Soil':(.14,180,.65),'Water':(.2,520,.6),'Pickup':(.14,1000,.06),'Success':(.32,660,.02),'Rain':(4,0,1)}
for name,(duration,freq,noise) in specs.items():
 samples=[];previous=0
 for i in range(round(duration*rate)):
  t=i/rate;progress=t/duration
  if name=='Rain':
   previous=.65*previous+.35*rng.uniform(-1,1);v=previous*.5
   # equal power end taper makes the 4s buffer join quiet without a click
   v*=min(1,t/.025,(duration-t)/.025)
  else:
   note=freq*(1 if name!='Success' else [1,1.25,1.5][min(2,int(progress*3))])
   tone=math.sin(2*math.pi*note*t)
   env=min(1,t/.004)*(1-progress)**2
   v=((1-noise)*tone+noise*rng.uniform(-1,1))*env*.5
  samples.append(struct.pack('<h',round(max(-1,min(1,v))*32767)))
 with wave.open(str(out/(name+'.wav')),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(rate);w.writeframes(b''.join(samples))
print('8 original WAVs generated')
