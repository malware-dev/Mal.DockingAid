"""Tiles the LCD region of every game test picture matching a prefix into one labelled contact sheet."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

shots, prefix, out = Path(sys.argv[1]), sys.argv[2], sys.argv[3]
columns = int(sys.argv[4]) if len(sys.argv) > 4 else 4
files = sorted(p for p in shots.glob(prefix + "*.png"))
if not files:
    sys.exit(f"no pictures in {shots} start with '{prefix}'")
tile = 420
label = 28
sheet = Image.new("RGB", (columns * tile, ((len(files) + columns - 1) // columns) * (tile + label)), "black")
draw = ImageDraw.Draw(sheet)
try:
    font = ImageFont.truetype("arial.ttf", 18)
except OSError:
    font = ImageFont.load_default()
for i, path in enumerate(files):
    image = Image.open(path).convert("RGB")
    w, h = image.size
    # The LCD fills about the middle 0.55 of every picture's height (DockingRig's close-up at 4.5 m); the square crop
    # takes a little more, so the screen's frame shows.
    side = int(h * 0.58)
    box = ((w - side) // 2, (h - side) // 2, (w + side) // 2, (h + side) // 2)
    crop = image.crop(box).resize((tile, tile))
    x, y = (i % columns) * tile, (i // columns) * (tile + label)
    sheet.paste(crop, (x, y + label))
    draw.text((x + 6, y + 4), path.stem, fill="yellow", font=font)
sheet.save(out)
print(f"{len(files)} pictures -> {out}")
