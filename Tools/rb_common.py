"""Shared helpers for the Rowbanic procedural asset generators."""
import os, random, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
PACK = os.path.abspath(os.path.join(HERE, ".."))
GA = os.path.join(PACK, "Assets", "Rowbanic", "GameAssets")
ART = os.path.join(GA, "Art")
FONTS = "/usr/share/fonts/truetype/google-fonts/ofl"

MANIFEST = []  # (relative path, kind, size, note)

def font(name, size):
    table = {
        "anton": "anton/Anton-Regular.ttf",
        "black": "archivoblack/ArchivoBlack-Regular.ttf",
        "comic": "comicrelief/ComicRelief-Bold.ttf",
        "serif": "cardo/Cardo-Bold.ttf",
    }
    return ImageFont.truetype(os.path.join(FONTS, table[name]), size)

def save(img, rel, note="", fmt=None):
    path = os.path.join(ART, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    ext = os.path.splitext(path)[1].lower()
    if ext in (".jpg", ".jpeg"):
        img.convert("RGB").save(path, quality=92, subsampling=0)
    else:
        img.save(path)
    MANIFEST.append(("Art/" + rel.replace(os.sep, "/"), ext[1:], "%dx%d" % img.size, note))
    return path

def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

def vgradient(size, top, bottom):
    w, h = size
    img = Image.new("RGB", size)
    d = ImageDraw.Draw(img)
    for y in range(h):
        d.line([(0, y), (w, y)], fill=lerp(top, bottom, y / max(1, h - 1)))
    return img

def outlined_text(draw, xy, text, fnt, fill, stroke, sw, anchor="la"):
    draw.text(xy, text, font=fnt, fill=fill, stroke_width=sw, stroke_fill=stroke, anchor=anchor)

# Palette
BLUE = (0, 183, 239, 255); BLUE_D = hexc("#066a96"); BLUE_L = hexc("#7fdcff")
INK = hexc("#0e0e18"); BLACK = hexc("#15151f")
WHITE = hexc("#f6f6fa"); GOLD = hexc("#f2c14e"); GOLD_D = hexc("#a8741a")
SUN = hexc("#ffd23f"); SUN_D = hexc("#f08a24")
PINK = hexc("#ff4fa3"); RED = hexc("#d6283a"); GREEN = hexc("#46b34a")
