"""Rowbanic in the design from the user's concept art + pixilart sprites:
black castle-head with cyan crown, two white eye panels, black body with cyan chest orb, cyan-striped arms and legs.
Everything here is real pixel art (drawn on a tiny grid, nearest-neighbour upscaled)."""
from rb_common import *

BLK = (13, 13, 13, 255); CY = (0, 183, 239, 255); WH = (255, 255, 255, 255); RED_T = (214, 40, 58, 255)
PAL = {
    "normal": dict(blk=BLK, cy=CY, wh=WH),
    "clone": dict(blk=(6, 6, 10, 255), cy=(0, 70, 95, 255), wh=(150, 160, 175, 255)),
}

def px(d, x0, y0, x1, y1, c): d.rectangle([x0, y0, x1, y1], fill=c)

# ---------------------------------------------------------------- 32x32 walk frames
def frame(direction="down", f=0, variant="normal", suit=False):
    p = PAL[variant]; blk, cy, wh = p["blk"], p["cy"], p["wh"]
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    bob = -1 if f in (1, 3) else 0
    d.ellipse([9, 27, 22, 31], fill=(0, 0, 0, 90))
    side = direction == "right"
    ls = {0: (0, 0), 1: (-2, 0), 2: (0, 0), 3: (0, -2)}[f]
    # legs (black with a cyan stripe)
    if not side:
        for x0, off in ((12, ls[0]), (17, ls[1])):
            px(d, x0, 24 + off, x0 + 2, 29, blk); px(d, x0 + 1, 25 + off, x0 + 1, 27, cy)
    else:
        o = {0: 0, 1: 2, 2: 0, 3: -2}[f]
        for x0 in (13 + o, 16 - o):
            px(d, x0, 24, x0 + 2, 29, blk); px(d, x0 + 1, 25, x0 + 1, 27, cy)
    # torso + arms
    if not side:
        sw = {0: (0, 0), 1: (1, -1), 2: (0, 0), 3: (-1, 1)}[f]
        for x0, s in ((8, sw[0]), (21, sw[1])):
            px(d, x0, 15 + bob + s, x0 + 2, 22 + bob + s, blk); px(d, x0 + 1, 16 + bob + s, x0 + 1, 20 + bob + s, cy)
        px(d, 11, 14 + bob, 20, 23 + bob, blk)
        if direction == "down":
            if suit:
                for (x, y) in ((13, 14), (14, 14), (17, 14), (18, 14), (14, 15), (17, 15)): d.point((x, y + bob), fill=wh)
                px(d, 15, 15 + bob, 16, 21 + bob, RED_T)
            else:
                for (a, b, y) in ((15, 16, 16), (14, 17, 17), (14, 17, 18), (15, 16, 19)): px(d, a, y + bob, b, y + bob, cy)
    else:
        px(d, 12, 14 + bob, 19, 23 + bob, blk)
        a = {0: 0, 1: 1, 2: 0, 3: -1}[f]
        px(d, 14 + a, 15 + bob, 17 + a, 22 + bob, blk); px(d, 15 + a, 16 + bob, 16 + a, 20 + bob, cy)
        if suit: px(d, 18, 15 + bob, 18, 20 + bob, RED_T)
    # head
    if not side:
        px(d, 10, 5 + bob, 21, 13 + bob, blk)
        px(d, 10, 4 + bob, 21, 5 + bob, cy)
        for a, b in ((10, 12), (15, 16), (19, 21)): px(d, a, 2 + bob, b, 3 + bob, cy)
        if direction == "down":
            for (y, a, b) in ((8, 11, 12), (9, 11, 13), (10, 11, 14), (11, 11, 14)): px(d, a, y + bob, b, y + bob, wh)
            for (y, a, b) in ((8, 19, 20), (9, 18, 20), (10, 17, 20), (11, 17, 20)): px(d, a, y + bob, b, y + bob, wh)
    else:
        px(d, 11, 5 + bob, 20, 13 + bob, blk)
        px(d, 11, 4 + bob, 20, 5 + bob, cy)
        for a, b in ((11, 12), (15, 16), (18, 20)): px(d, a, 2 + bob, b, 3 + bob, cy)
        for (y, a, b) in ((8, 18, 19), (9, 17, 19), (10, 16, 19), (11, 16, 19)): px(d, a, y + bob, b, y + bob, wh)
    return img

def sheet(variant="normal", suit=False):
    s = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for row, dn in enumerate(["down", "left", "right", "up"]):
        for f in range(4):
            fr = frame("right", f, variant, suit).transpose(Image.FLIP_LEFT_RIGHT) if dn == "left" else frame(dn, f, variant, suit)
            s.paste(fr, (f * 32, row * 32))
    return s

def make_sprites():
    for name, variant, suit in (("rowbanic", "normal", False), ("rowbanic_suit", "normal", True), ("swarm_clone", "clone", False)):
        sh = sheet(variant, suit)
        save(sh, "Sprites/Characters/%s_walk_s32x32.png" % name, "4x4 walk sheet: rows down,left,right,up; cols 4 frames")
        save(sh.crop((0, 0, 32, 32)), "Sprites/Characters/%s_idle.png" % name, "single idle frame")

# ---------------------------------------------------------------- 64x64 pixel portraits (x8 -> 512)
def eye_cols(kind, side):
    """returns list of (x_offset 0..10 from outer edge, ytop, ybot) for one eye panel."""
    cols = []
    for x in range(11):
        t = 24; b = 35
        if kind == "angry": t = 24 + int(x * 0.6)
        elif kind == "sad": t = 30 - int(x * 0.6)
        elif kind == "smug": t = 30 if side == "L" else 26
        elif kind == "panic": t = 22; b = 37
        elif kind == "shocked": t = 23; b = 36
        elif kind == "closed": t = 31; b = 33
        elif kind == "confused": t = 24 if side == "L" else 24 + int(x * 0.6)
        if x in (0, 10) and kind in ("neutral", "glowup", "shocked", "panic"): t += 1; b -= 1
        cols.append((x, t, b))
    return cols

def portrait(expr, suit=False):
    S = 64; img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    blk, cy, wh = BLK, CY, WH
    eye_col = wh
    kind = {"neutral": "neutral", "smug": "smug", "panic": "panic", "sad": "sad", "glowup": "glowup", "shocked": "shocked", "angry": "angry", "confused": "confused"}[expr]
    if expr == "angry": eye_col = (255, 160, 150, 255)
    # shoulders / body
    d.polygon([(2, 63), (8, 50), (14, 48), (49, 48), (55, 50), (61, 63)], fill=blk)
    px(d, 6, 53, 9, 63, cy); px(d, 54, 53, 57, 63, cy)
    if suit:
        for (x0, y0) in ((26, 48), (35, 48)):
            d.polygon([(x0, y0), (x0 + 3, y0), (x0 + 3, y0 + 7)] if x0 == 26 else [(x0, y0), (x0 + 3, y0), (x0, y0 + 7)], fill=wh)
        px(d, 30, 50, 33, 63, RED_T); px(d, 29, 48, 34, 51, (170, 25, 40, 255))
    else:
        for (y, a, b) in ((53, 29, 34), (54, 28, 35), (55, 27, 36), (56, 27, 36), (57, 27, 36), (58, 27, 36), (59, 28, 35), (60, 29, 34)): px(d, a, y, b, y, cy)
    # head + crown
    px(d, 16, 16, 47, 47, blk)
    px(d, 15, 13, 48, 15, cy)
    for a, b in ((15, 22), (27, 36), (41, 48)): px(d, a, 9, b, 12, cy)
    # eyes
    for side, x0 in (("L", 19), ("R", 34)):
        for (x, t, b) in eye_cols(kind, side):
            xx = x0 + x if side == "L" else x0 + (10 - x)
            if kind == "confused" and side == "R": t = 24 + int(x * 0.6)
            px(d, xx, t, xx, b, eye_col)
    # pupils / extras
    if expr == "panic":
        px(d, 23, 30, 24, 31, blk); px(d, 39, 30, 40, 31, blk)
        for (x, y) in ((11, 20), (52, 22), (54, 34)): px(d, x, y, x, y + 2, (140, 215, 255, 255)); px(d, x - 1, y + 2, x + 1, y + 3, (140, 215, 255, 255))
    elif expr == "shocked":
        px(d, 23, 29, 25, 31, blk); px(d, 38, 29, 40, 31, blk)
    elif expr == "glowup":
        for (x, y) in ((24, 29), (39, 29)):
            px(d, x - 1, y, x + 1, y, cy); px(d, x, y - 1, x, y + 1, cy)
        for (x, y) in ((8, 14), (55, 10), (5, 38), (58, 36), (32, 3)):
            px(d, x - 2, y, x + 2, y, (255, 230, 110, 255)); px(d, x, y - 2, x, y + 2, (255, 230, 110, 255)); px(d, x, y, x, y, wh)
    elif expr == "sad":
        px(d, 22, 37, 23, 40, (140, 215, 255, 255))
        for (x, y, w) in ((18, 2, 12), (28, 0, 14), (40, 2, 12)): px(d, x, y, x + w, y + 4, (88, 98, 122, 255))
        px(d, 18, 4, 52, 6, (88, 98, 122, 255))
        for x in [x for x in range(8, 58, 6) if x < 15 or x > 48]:
            px(d, x, 14 + (x % 5), x, 17 + (x % 5), (140, 180, 255, 255)); px(d, x, 20 + (x % 7), x, 22 + (x % 7), (140, 180, 255, 255))
    elif expr == "angry":
        for (x, y, w) in ((52, 12, 3), ):
            px(d, 50, 10, 52, 10, RED_T); px(d, 54, 10, 56, 10, RED_T); px(d, 50, 14, 52, 14, RED_T); px(d, 54, 14, 56, 14, RED_T)
            px(d, 50, 10, 50, 12, RED_T); px(d, 56, 10, 56, 12, RED_T); px(d, 50, 13, 50, 14, RED_T); px(d, 56, 13, 56, 14, RED_T)
    elif expr == "confused":
        q = ["01110", "10001", "00001", "00110", "00100", "00000", "00100"]
        for r, row in enumerate(q):
            for c, ch in enumerate(row):
                if ch == "1": px(d, 53 + c * 1, 20 + r, 53 + c, 20 + r, wh)
        # make the ? chunkier
        q2 = Image.new("RGBA", (5, 7), (0, 0, 0, 0))
        for r, row in enumerate(q):
            for c, ch in enumerate(row):
                if ch == "1": q2.putpixel((c, r), wh)
        img.alpha_composite(q2.resize((10, 14), Image.NEAREST), (50, 8))
    return img

def make_portraits():
    for e in ("neutral", "smug", "panic", "sad", "glowup", "shocked", "angry", "confused"):
        save(portrait(e).resize((512, 512), Image.NEAREST), "Sprites/Portraits/rowbanic_%s.png" % e, "dialogue portrait (true pixel art, 64x64 grid x8)")
    save(portrait("neutral", True).resize((512, 512), Image.NEAREST), "Sprites/Portraits/rowbanic_suit.png", "dialogue portrait, tie + collar")

if __name__ == "__main__":
    make_sprites(); make_portraits()
