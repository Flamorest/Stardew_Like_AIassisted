"""Connected alpha components, retaining exact source pixels for extraction."""
import numpy as np
def components(image):
 w,h=image.size;mask=bytearray((np.array(image.getchannel('A'))>64).reshape(-1));groups=[]
 for index in range(w*h):
  if not mask[index]:continue
  mask[index]=0;queue=[index];pixels=[]
  while queue:
   p=queue.pop();pixels.append(p);x=p%w;y=p//w
   for n in (p-1 if x else -1,p+1 if x<w-1 else -1,p-w if y else -1,p+w if y<h-1 else -1):
    if n>=0 and mask[n]:mask[n]=0;queue.append(n)
  if len(pixels)>3:groups.append(pixels)
 return groups
def bounds(group,width):
 xy=np.array(group);x=xy%width;y=xy//width
 return int(x.min()),int(y.min()),int(x.max())+1,int(y.max())+1
