import sys, os
from PIL import Image, ImageDraw
d, out = sys.argv[1], sys.argv[2]
names = sys.argv[3].split(',')
W, H = 300, 250
img = Image.new('RGB', (W * 6 + 160, H * len(names)), 'white'); dr = ImageDraw.Draw(img)
for r, n in enumerate(names):
    dr.text((8, r * H + H // 2), n, fill='black')
    for k in range(6):
        p = os.path.join(d, f'{n}_{k}.png')
        if os.path.exists(p): img.paste(Image.open(p), (160 + k * W, r * H))
img.save(out)
