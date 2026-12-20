"""Bake the web game's CSS hue/saturation/brightness filters onto its existing cart-front artwork."""
import math
import sys
import uuid
from pathlib import Path
import numpy as np
from PIL import Image

source=Image.open(sys.argv[1]).convert('RGB').resize((1920,165),Image.Resampling.LANCZOS)
out=Path(sys.argv[2])/'Web'
out.mkdir(parents=True,exist_ok=True)
template=(Path(sys.argv[2])/'Text'/'btn_coach.png.meta').read_text()
# Indexed exactly like src/road.css: hue in degrees, saturation, brightness.
filters=[(170,.85,1),(100,.68,.85),(302,1.15,1),(29,1,1.36),
         (204,.76,1),(322,1,1.3),(144,.68,1),(15,1,1.25)]
for idx,(angle,sat,brightness) in enumerate(filters,1):
 c,s=math.cos(math.radians(angle)),math.sin(math.radians(angle))
 hue=np.array([[.213+.787*c-.213*s,.715-.715*c-.715*s,.072-.072*c+.928*s],
               [.213-.213*c+.143*s,.715+.285*c+.140*s,.072-.072*c-.283*s],
               [.213-.213*c-.787*s,.715-.715*c+.715*s,.072+.928*c+.072*s]],dtype=np.float32)
 saturation=np.array([[.213+.787*sat,.715-.715*sat,.072-.072*sat],
                      [.213-.213*sat,.715+.285*sat,.072-.072*sat],
                      [.213-.213*sat,.715-.715*sat,.072+.928*sat]],dtype=np.float32)
 data=np.asarray(source,dtype=np.float32)/255
 data=np.clip(data@hue.T,0,1)
 data=np.clip(data@saturation.T,0,1)
 data=np.clip(data*brightness,0,1)
 name=f'cart-finish-{idx}.png'
 Image.fromarray(np.rint(data*255).astype(np.uint8),'RGB').save(out/name,optimize=True)
 meta=out/(name+'.meta')
 if not meta.exists(): meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
