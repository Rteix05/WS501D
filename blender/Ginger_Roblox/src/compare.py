import sys
from PIL import Image, ImageDraw, ImageOps
base = sys.argv[1]
ref = Image.open(base + '/ref/concept_sheet.png').convert('RGB')
W, H = ref.size; tw, th = W // 3, H // 2
tiles = {'three_quarter': (1, 0), 'front': (0, 0), 'left': (2, 0), 'right': (0, 1), 'back': (1, 1), 'top': (2, 1)}
order = ['front', 'back', 'left', 'right', 'three_quarter', 'top']
S = 300
out = Image.new('RGB', (2 * S + 30, len(order) * (S + 30) + 10), 'white')
d = ImageDraw.Draw(out)
for i, v in enumerate(order):
    cx, cy = tiles[v]
    t = ref.crop((cx * tw, cy * th, (cx + 1) * tw, (cy + 1) * th))
    t = ImageOps.contain(t, (S, S))
    r = ImageOps.contain(Image.open(f'{base}/renders/view_{v}.png').convert('RGB'), (S, S))
    y = 10 + i * (S + 30)
    out.paste(t, (10, y + 20)); out.paste(r, (20 + S, y + 20))
    d.text((10, y + 4), f'{v.upper()} - planche Gemini', fill='black'); d.text((20 + S, y + 4), f'{v.upper()} - modele 3D', fill='black')
out.save(base + '/renders/comparison_6views.png')
