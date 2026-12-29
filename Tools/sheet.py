"""Puts screenshots on one sheet to look at them: sheet.py out.jpg cols width name1 name2 ..."""
import sys, glob, os
from PIL import Image, ImageDraw
S = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Screenshots')
out, cols, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); files = []
for p in sys.argv[4:]: files += sorted(glob.glob(os.path.join(S, p + '*.png')))
h = w * 3 // 4; rows = -(-len(files) // cols); b = Image.new('RGB', (cols * w, rows * h))
for i, f in enumerate(files):
    im = Image.open(f).convert('RGB').resize((w, h)); ImageDraw.Draw(im).text((6, 4), os.path.basename(f)[:-4], fill=(255, 0, 0)); b.paste(im, (i % cols * w, i // cols * h))
b.save(out, quality=90); print(b.size, len(files))
