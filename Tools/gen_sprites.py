"""Pixel-art character sheets, props, items, icons, effects."""
from rb_common import *

OUT = INK

def R(d, x0, y0, x1, y1, c):
    d.rectangle([x0, y0, x1, y1], fill=c)

def blocky(spec, direction="down", frame=0, S=32):
    """One 32x32 frame of a blocky top-down character. direction: down/up/right (left = flipped right)."""
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    bob = -1 if frame in (1, 3) else 0
    d.ellipse([9, 27, 22, 31], fill=(0, 0, 0, 70))
    side = direction == "right"
    # legs
    ls = {0: (0, 0), 1: (-2, 0), 2: (0, 0), 3: (0, -2)}[frame]
    if not side:
        R(d, 12, 24 + ls[0], 14, 28, spec["leg"]); R(d, 17, 24 + ls[1], 19, 28, spec["leg"])
        R(d, 12, 28, 14, 29, spec["shoe"]); R(d, 17, 28, 19, 29, spec["shoe"])
    else:
        off = {0: 0, 1: 2, 2: 0, 3: -2}[frame]
        R(d, 13 + off, 24, 15 + off, 28, spec["leg"]); R(d, 16 - off, 24, 18 - off, 28, spec["leg"])
        R(d, 13 + off, 28, 16 + off, 29, spec["shoe"]); R(d, 16 - off, 28, 19 - off, 29, spec["shoe"])
    # torso + arms
    if not side:
        sw = {0: (0, 0), 1: (1, -1), 2: (0, 0), 3: (-1, 1)}[frame]
        R(d, 9, 15 + bob + sw[0], 10, 21 + bob + sw[0], spec["arm"])
        R(d, 21, 15 + bob + sw[1], 22, 21 + bob + sw[1], spec["arm"])
        d.rectangle([11, 14 + bob, 20, 23 + bob], fill=spec["body"], outline=OUT)
    else:
        d.rectangle([12, 14 + bob, 19, 23 + bob], fill=spec["body"], outline=OUT)
        a = {0: 0, 1: 1, 2: 0, 3: -1}[frame]
        R(d, 14 + a, 15 + bob, 17 + a, 21 + bob, spec["arm"])
    acc = spec.get("acc")
    if acc == "tie" and direction == "down":
        R(d, 15, 14 + bob, 16, 15 + bob, WHITE); R(d, 15, 15 + bob, 16, 21 + bob, RED)
        R(d, 12, 14 + bob, 14, 15 + bob, WHITE); R(d, 17, 14 + bob, 19, 15 + bob, WHITE)
    if acc == "tie" and side:
        R(d, 17, 15 + bob, 18, 20 + bob, RED)
    if acc == "hoodie_strings" and direction == "down":
        R(d, 14, 15 + bob, 14, 18 + bob, WHITE); R(d, 17, 15 + bob, 17, 18 + bob, WHITE)
    # head
    hx0, hx1 = (10, 21) if not side else (11, 20)
    hy0, hy1 = 4 + bob, 13 + bob
    hs = spec["head_style"]
    d.rectangle([hx0, hy0, hx1, hy1], fill=spec["head"], outline=OUT)
    if hs == "castle":
        for (a, b) in ((10, 12), (15, 16), (19, 21)):
            if side: a, b = max(a, 11), min(b, 20)
            R(d, a, 2 + bob, b, 4 + bob, spec["head"]); d.rectangle([a, 2 + bob, b, 4 + bob], outline=OUT)
        R(d, hx0 + 1, hy0 + 1, hx1 - 1, hy0 + 1, spec["head_hi"])
    elif hs == "hair":
        R(d, hx0, hy0 - 1, hx1, hy0 + 2, spec["hair"]); R(d, hx0 - 1, hy0, hx0, hy1 - 2, spec["hair"]); R(d, hx1, hy0, hx1 + 1, hy1 - 2, spec["hair"])
        d.rectangle([hx0 - 1, hy0 - 1, hx1 + 1, hy0 + 2], outline=OUT)
        if direction == "up": R(d, hx0, hy0, hx1, hy1 - 1, spec["hair"])
    elif hs == "round":
        for (x, y) in ((hx0, hy0), (hx1, hy0), (hx0, hy1), (hx1, hy1)):
            img.putpixel((x, y), (0, 0, 0, 0))
    if direction != "up":
        fs = spec["face_style"]
        if fs == "mask":      # Rowbanic white mask + black eyes + drippy mouth
            if not side:
                R(d, 12, 7 + bob, 19, 12 + bob, WHITE)
                R(d, 13, 8 + bob, 14, 10 + bob, BLACK); R(d, 17, 8 + bob, 18, 10 + bob, BLACK)
                R(d, 14, 12 + bob, 17, 12 + bob, BLACK); R(d, 15, 13 + bob, 15, 15 + bob, BLACK)
            else:
                R(d, 15, 7 + bob, 19, 12 + bob, WHITE)
                R(d, 17, 8 + bob, 18, 10 + bob, BLACK)
                R(d, 16, 12 + bob, 19, 12 + bob, BLACK); R(d, 17, 13 + bob, 17, 14 + bob, BLACK)
        elif fs == "dots":
            if not side:
                R(d, 13, 8 + bob, 14, 9 + bob, BLACK); R(d, 17, 8 + bob, 18, 9 + bob, BLACK)
                R(d, 15, 11 + bob, 16, 11 + bob, BLACK)
            else:
                R(d, 17, 8 + bob, 18, 9 + bob, BLACK); R(d, 17, 11 + bob, 19, 11 + bob, BLACK)
        elif fs == "skin":
            if not side:
                R(d, 13, 8 + bob, 14, 9 + bob, BLACK); R(d, 17, 8 + bob, 18, 9 + bob, BLACK)
                R(d, 15, 11 + bob, 16, 11 + bob, hexc("#c4574f"))
            else:
                R(d, 17, 8 + bob, 18, 9 + bob, BLACK); R(d, 17, 11 + bob, 18, 11 + bob, hexc("#c4574f"))
        elif fs == "shades":
            if not side:
                R(d, 12, 8 + bob, 19, 9 + bob, BLACK); R(d, 15, 11 + bob, 16, 11 + bob, BLACK)
            else:
                R(d, 15, 8 + bob, 19, 9 + bob, BLACK)
    if side is False and direction == "down" and spec.get("blush"):
        R(d, 12, 10 + bob, 12, 10 + bob, hexc("#ff9bb5")); R(d, 19, 10 + bob, 19, 10 + bob, hexc("#ff9bb5"))
    return img

SPECS = {
    "rob": dict(head=WHITE, head_style="round", face_style="dots", body=hexc("#e8e8f0"), arm=hexc("#e8e8f0"), leg=hexc("#d0d0dc"), shoe=hexc("#9a9ab0"), head_hi=WHITE),
    "mina": dict(head=hexc("#f1c9a5"), head_style="hair", hair=hexc("#4a2f27"), face_style="skin", body=hexc("#a98bd9"), arm=hexc("#a98bd9"), leg=hexc("#3b3f6b"), shoe=WHITE, acc="hoodie_strings", head_hi=WHITE, blush=True),
    "slap_noob": dict(head=hexc("#ffd84a"), head_style="round", face_style="dots", body=hexc("#2f66d0"), arm=hexc("#ffd84a"), leg=hexc("#59b44f"), shoe=hexc("#59b44f"), head_hi=WHITE),
    "barista": dict(head=hexc("#d9a77e"), head_style="hair", hair=hexc("#222222"), face_style="skin", body=hexc("#7a4b2a"), arm=hexc("#7a4b2a"), leg=hexc("#2b2b2b"), shoe=BLACK, head_hi=WHITE),
    "chat_blue": dict(head=hexc("#6fb7ff"), head_style="round", face_style="dots", body=hexc("#3c7fd6"), arm=hexc("#3c7fd6"), leg=hexc("#2a5aa0"), shoe=WHITE, head_hi=WHITE),
    "chat_green": dict(head=hexc("#7ee29a"), head_style="round", face_style="dots", body=hexc("#3aa862"), arm=hexc("#3aa862"), leg=hexc("#27774a"), shoe=WHITE, head_hi=WHITE),
    "chat_pink": dict(head=hexc("#ff9fd0"), head_style="round", face_style="dots", body=hexc("#d6559b"), arm=hexc("#d6559b"), leg=hexc("#933a6c"), shoe=WHITE, head_hi=WHITE),
}

def walk_sheet(spec):
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for row, dname in enumerate(["down", "left", "right", "up"]):
        for f in range(4):
            if dname == "left":
                fr = blocky(spec, "right", f).transpose(Image.FLIP_LEFT_RIGHT)
            else:
                fr = blocky(spec, dname, f)
            sheet.paste(fr, (f * 32, row * 32))
    return sheet

def make_characters():
    for name, spec in SPECS.items():
        sheet = walk_sheet(spec)
        save(sheet, "Sprites/Characters/%s_walk_s32x32.png" % name, "4x4 walk sheet: rows down,left,right,up; cols 4 frames")
        save(sheet.crop((0, 0, 32, 32)), "Sprites/Characters/%s_idle.png" % name, "single idle frame")
    import gen_rowbanic; gen_rowbanic.make_sprites()
    make_seek(); make_sun()

# ---------- Seek (one-eyed ink blob, green halo) ----------
def make_seek():
    sheet = Image.new("RGBA", (192, 64), (0, 0, 0, 0))
    for f in range(3):
        img = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        d.ellipse([10, 52, 54, 62], fill=(0, 0, 0, 80))
        # ink body
        d.ellipse([8, 16, 56, 58], fill=BLACK, outline=INK)
        d.rectangle([8, 36, 56, 56], fill=BLACK)
        for x in (12, 22, 33, 44):
            d.rectangle([x, 56, x + 5, 60 + (f * 2 + x) % 4], fill=BLACK)  # drips
        # halo dots
        for i in range(7):
            a = math.pi * (1.05 + i * 0.15)
            x = 32 + math.cos(a) * 26; y = 22 + math.sin(a) * 17
            d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=hexc("#59e06a"), outline=hexc("#1c7a2f"))
        # eye
        d.ellipse([20, 24, 44, 46], fill=WHITE, outline=INK)
        px = (-3, 0, 3)[f]
        d.ellipse([28 + px, 30, 37 + px, 41], fill=INK)
        d.ellipse([30 + px, 32, 32 + px, 34], fill=WHITE)
        sheet.paste(img, (f * 64, 0))
    save(sheet, "Sprites/Characters/seek_idle_s64x64.png", "3-frame idle: eye looks left/centre/right")

# ---------- The Sun ----------
def make_sun():
    sheet = Image.new("RGBA", (192, 64), (0, 0, 0, 0))
    for f in range(3):
        img = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        rot = f * (math.pi / 24)
        for i in range(12):
            a = rot + i * math.pi / 6
            x0, y0 = 32 + math.cos(a) * 20, 32 + math.sin(a) * 20
            x1, y1 = 32 + math.cos(a) * 30, 32 + math.sin(a) * 30
            d.line([x0, y0, x1, y1], fill=SUN_D, width=4)
        d.ellipse([12, 12, 52, 52], fill=SUN, outline=SUN_D, width=2)
        d.ellipse([17, 17, 30, 30], fill=hexc("#fff3a8"))
        d.rectangle([17, 27, 28, 32], fill=INK); d.rectangle([34, 27, 45, 32], fill=INK); d.rectangle([28, 28, 34, 29], fill=INK)
        d.line([22, 41, 28, 44, 36, 44, 42, 40], fill=INK, width=2)
        d.rectangle([18, 28, 20, 29], fill=hexc("#8ad0ff"))
        sheet.paste(img, (f * 64, 0))
    save(sheet, "Sprites/Characters/the_sun_idle_s64x64.png", "3-frame idle: rotating rays, shades on")

# ---------- Items / icons (32x32, hand-built) ----------
def icon(draw_fn):
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); draw_fn(ImageDraw.Draw(img), img); return img

def i_gx(d, img):
    d.rectangle([6, 12, 20, 24], fill=hexc("#8a3fd1"), outline=INK)
    for x in (7, 11, 15): d.rectangle([x, 5, x + 3, 13], fill=hexc("#b46bf0"), outline=INK)
    d.rectangle([19, 14, 25, 18], fill=hexc("#b46bf0"), outline=INK)
    d.rectangle([5, 22, 21, 26], fill=hexc("#ff4fa3"), outline=INK)
    d.rectangle([9, 15, 12, 16], fill=hexc("#ffd6f4"))
def i_tie(d, img):
    d.polygon([(13, 4), (19, 4), (18, 9), (14, 9)], fill=RED, outline=INK)
    d.polygon([(14, 9), (18, 9), (21, 26), (16, 29), (11, 26)], fill=RED, outline=INK)
    d.line([16, 11, 16, 25], fill=hexc("#ff7080"))
def i_shades(d, img):
    d.rectangle([3, 12, 13, 19], fill=BLACK, outline=INK); d.rectangle([18, 12, 28, 19], fill=BLACK, outline=INK)
    d.rectangle([13, 13, 18, 14], fill=BLACK); d.rectangle([5, 13, 7, 14], fill=hexc("#8ad0ff")); d.rectangle([20, 13, 22, 14], fill=hexc("#8ad0ff"))
def i_sunscreen(d, img):
    d.rectangle([10, 8, 21, 28], fill=hexc("#ffb02e"), outline=INK); d.rectangle([12, 3, 19, 8], fill=WHITE, outline=INK)
    d.ellipse([12, 14, 19, 21], fill=SUN, outline=SUN_D)
def i_coffee(d, img):
    d.rectangle([7, 12, 21, 26], fill=WHITE, outline=INK); d.rectangle([8, 13, 20, 16], fill=hexc("#6b3f22"))
    d.arc([19, 14, 28, 23], 270, 90, fill=INK, width=2)
    for x in (10, 14, 18): d.line([x, 3, x + 1, 9], fill=hexc("#c8c8d8"), width=1)
def i_heart(d, img):
    d.ellipse([5, 7, 16, 18], fill=PINK, outline=INK); d.ellipse([15, 7, 26, 18], fill=PINK, outline=INK)
    d.polygon([(6, 15), (25, 15), (16, 27)], fill=PINK, outline=INK); d.rectangle([8, 12, 24, 16], fill=PINK)
def i_star(d, img):
    pts = []
    for k in range(10):
        r = 13 if k % 2 == 0 else 6; a = -math.pi / 2 + k * math.pi / 5
        pts.append((16 + r * math.cos(a), 16 + r * math.sin(a)))
    d.polygon(pts, fill=GOLD, outline=GOLD_D)
def i_phone(d, img):
    d.rectangle([9, 3, 23, 29], fill=hexc("#2a2a3c"), outline=INK); d.rectangle([11, 6, 21, 25], fill=hexc("#8fd0ff"))
    d.rectangle([12, 9, 19, 11], fill=WHITE); d.rectangle([13, 14, 20, 16], fill=hexc("#cfe9ff"))
def i_crown(d, img):
    d.polygon([(4, 24), (4, 10), (10, 17), (16, 6), (22, 17), (28, 10), (28, 24)], fill=GOLD, outline=GOLD_D)
    d.rectangle([4, 24, 28, 27], fill=GOLD_D)
    for x in (10, 16, 22): d.ellipse([x - 1, 19, x + 1, 21], fill=RED)
def i_note(d, img):
    d.rectangle([6, 4, 26, 28], fill=hexc("#fff3c4"), outline=INK)
    for y in (9, 13, 17, 21): d.line([9, y, 23, y], fill=hexc("#a08d52"))
def i_crystal(d, img):
    d.polygon([(16, 2), (25, 12), (16, 29), (7, 12)], fill=hexc("#6fe0ff"), outline=hexc("#1b6c8a"))
    d.polygon([(16, 2), (16, 29), (7, 12)], fill=hexc("#b9f2ff"))
def i_coin(d, img):
    d.ellipse([5, 5, 26, 26], fill=GOLD, outline=GOLD_D, width=2); d.rectangle([14, 10, 17, 21], fill=GOLD_D)
def i_excl(d, img):
    d.rectangle([13, 4, 18, 19], fill=RED, outline=INK); d.rectangle([13, 23, 18, 28], fill=RED, outline=INK)
def i_quest(d, img):
    d.ellipse([9, 3, 23, 17], fill=GOLD, outline=INK, width=2); d.rectangle([14, 15, 18, 20], fill=GOLD, outline=INK); d.rectangle([14, 24, 18, 28], fill=GOLD, outline=INK)
def i_hand(d, img):
    d.rectangle([11, 10, 22, 26], fill=hexc("#ffe0bd"), outline=INK)
    for x in (11, 14, 17, 20): d.rectangle([x, 4, x + 2, 12], fill=hexc("#ffe0bd"), outline=INK)
def i_cloud(d, img):
    d.ellipse([4, 12, 17, 24], fill=WHITE, outline=INK); d.ellipse([11, 6, 25, 20], fill=WHITE, outline=INK); d.ellipse([16, 13, 29, 24], fill=WHITE, outline=INK)
    d.rectangle([7, 18, 26, 24], fill=WHITE)
def i_moon(d, img):
    d.ellipse([6, 4, 28, 27], fill=hexc("#fff3b0"), outline=hexc("#b9a94f")); d.ellipse([13, 2, 33, 25], fill=(0, 0, 0, 0))
    # carve crescent
    px = img.load()
    for y in range(32):
        for x in range(32):
            if (x - 21) ** 2 + (y - 13) ** 2 < 11 ** 2: px[x, y] = (0, 0, 0, 0)
def i_sun_icon(d, img):
    for k in range(8):
        a = k * math.pi / 4; d.line([16 + 8 * math.cos(a), 16 + 8 * math.sin(a), 16 + 14 * math.cos(a), 16 + 14 * math.sin(a)], fill=SUN_D, width=2)
    d.ellipse([9, 9, 23, 23], fill=SUN, outline=SUN_D)
def i_info(d, img):
    d.ellipse([3, 3, 28, 28], fill=BLUE, outline=INK, width=2); d.rectangle([14, 13, 17, 23], fill=WHITE); d.rectangle([14, 8, 17, 10], fill=WHITE)
def i_save(d, img):
    d.rectangle([5, 5, 26, 26], fill=hexc("#4a6fa5"), outline=INK); d.rectangle([9, 5, 22, 12], fill=hexc("#dfe8f5")); d.rectangle([10, 17, 21, 26], fill=hexc("#2a3f66"))
def i_gear(d, img):
    for k in range(8):
        a = k * math.pi / 4; d.line([16, 16, 16 + 12 * math.cos(a), 16 + 12 * math.sin(a)], fill=hexc("#9aa5b8"), width=5)
    d.ellipse([7, 7, 25, 25], fill=hexc("#b7c2d4"), outline=INK); d.ellipse([12, 12, 20, 20], fill=(0, 0, 0, 0))
def i_door(d, img):
    d.rectangle([5, 2, 26, 29], fill=hexc("#8a5a35"), outline=INK); d.rectangle([8, 5, 23, 26], fill=hexc("#a8713f")); d.ellipse([19, 15, 22, 18], fill=GOLD)
def i_aura(d, img):
    d.ellipse([4, 4, 27, 27], outline=hexc("#b46bf0"), width=3); d.ellipse([9, 9, 22, 22], outline=hexc("#ff4fa3"), width=2); d.ellipse([14, 14, 17, 17], fill=WHITE)
def i_cringe(d, img):
    d.ellipse([4, 4, 27, 27], fill=hexc("#ffd84a"), outline=INK, width=2)
    d.rectangle([10, 11, 12, 14], fill=INK); d.rectangle([19, 11, 21, 14], fill=INK); d.line([11, 22, 14, 20, 18, 22, 21, 20], fill=INK, width=2)
    d.polygon([(25, 6), (28, 11), (22, 11)], fill=hexc("#6fd0ff"))
ICONS = dict(item_gx_glove=i_gx, item_red_tie=i_tie, item_sunglasses=i_shades, item_sunscreen=i_sunscreen, item_coffee=i_coffee,
             icon_heart=i_heart, icon_aura=i_aura, icon_cringe=i_cringe, icon_star=i_star, item_phone=i_phone, item_crown=i_crown, item_note=i_note,
             item_save_crystal=i_crystal, icon_coin=i_coin, marker_exclaim=i_excl, marker_quest=i_quest, marker_interact_hand=i_hand,
             icon_cloud=i_cloud, icon_moon=i_moon, icon_sun=i_sun_icon, icon_about=i_info, icon_saves=i_save, icon_options=i_gear, icon_door=i_door)

def make_icons():
    for name, fn in ICONS.items():
        folder = "Icons" if name.startswith(("icon_", "marker_")) else "Items"
        img = icon(fn)
        save(img, "Sprites/%s/%s.png" % (folder, name), "32x32 icon")
        # 128x128 nearest-upscaled variant for HUD/inventory use
        save(img.resize((128, 128), Image.NEAREST), "Sprites/%s/%s_x4.png" % (folder, name), "4x nearest upscale")

# ---------- Props / effects ----------
def make_props():
    # tree 64x96
    img = Image.new("RGBA", (64, 96), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse([12, 86, 52, 95], fill=(0, 0, 0, 70)); d.rectangle([27, 52, 37, 90], fill=hexc("#7a4b2a"), outline=INK)
    for (x, y, r) in ((32, 22, 22), (16, 38, 16), (48, 38, 16), (32, 40, 18)):
        d.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#3f9f45"), outline=hexc("#1d5a24"), width=2)
    d.ellipse([22, 12, 34, 22], fill=hexc("#7edc78"))
    save(img, "Sprites/Props/prop_tree.png", "tree, pivot bottom-centre")
    # bush
    img = Image.new("RGBA", (48, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for (x, y, r) in ((14, 18, 11), (30, 17, 12), (22, 12, 11)): d.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#4cb050"), outline=hexc("#1d5a24"), width=2)
    save(img, "Sprites/Props/prop_bush.png", "bush")
    # rock
    img = Image.new("RGBA", (32, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.polygon([(3, 22), (6, 9), (16, 3), (27, 9), (30, 22)], fill=hexc("#8d93a3"), outline=INK); d.polygon([(6, 9), (16, 3), (14, 12)], fill=hexc("#b9bfcd"))
    save(img, "Sprites/Props/prop_rock.png", "rock")
    # bench
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([4, 10, 59, 18], fill=hexc("#a8713f"), outline=INK); d.rectangle([4, 4, 59, 9], fill=hexc("#8a5a35"), outline=INK)
    for x in (8, 52): d.rectangle([x, 18, x + 3, 28], fill=hexc("#5a3a20"), outline=INK)
    save(img, "Sprites/Props/prop_bench.png", "bench")
    # cafe table + chairs
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse([10, 54, 54, 62], fill=(0, 0, 0, 60)); d.rectangle([29, 28, 35, 54], fill=hexc("#6b4a2b"), outline=INK)
    d.ellipse([8, 14, 56, 36], fill=hexc("#f2d9a8"), outline=INK, width=2); d.ellipse([22, 20, 42, 28], fill=WHITE, outline=hexc("#c9b27a"))
    save(img, "Sprites/Props/prop_cafe_table.png", "round cafe table")
    # cafe building 192x160
    img = Image.new("RGBA", (192, 160), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([8, 56, 184, 152], fill=hexc("#f0d9b5"), outline=INK, width=3)
    d.polygon([(0, 60), (96, 8), (192, 60)], fill=hexc("#b8473a"), outline=INK)
    for k in range(8): d.line([k * 24, 60, 96 + (k - 4) * 6, 12 + abs(k - 4) * 3], fill=hexc("#8f3329"))
    d.rectangle([76, 92, 116, 152], fill=hexc("#8a5a35"), outline=INK, width=2); d.ellipse([105, 122, 110, 127], fill=GOLD)
    for x in (22, 134):
        d.rectangle([x, 80, x + 36, 118], fill=hexc("#9fdcff"), outline=INK, width=2); d.line([x + 18, 80, x + 18, 118], fill=INK, width=2)
    d.rectangle([54, 62, 138, 80], fill=hexc("#3a2418"), outline=INK); d.text((62, 64), "COFFEE", fill=GOLD, font=font("anton", 16))
    save(img, "Sprites/Props/prop_cafe_building.png", "cafe exterior, pivot bottom-centre")
    # house
    img = Image.new("RGBA", (160, 144), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([10, 52, 150, 138], fill=hexc("#e4e8f4"), outline=INK, width=3); d.polygon([(0, 56), (80, 6), (160, 56)], fill=hexc("#4a6fa5"), outline=INK)
    d.rectangle([62, 84, 98, 138], fill=hexc("#8a5a35"), outline=INK, width=2)
    d.rectangle([20, 72, 50, 100], fill=hexc("#9fdcff"), outline=INK, width=2); d.rectangle([110, 72, 140, 100], fill=hexc("#9fdcff"), outline=INK, width=2)
    save(img, "Sprites/Props/prop_house.png", "house exterior")
    # sign, lamp, flowers, campfire, fence
    img = Image.new("RGBA", (32, 48), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([14, 22, 18, 46], fill=hexc("#6b4a2b"), outline=INK); d.rectangle([3, 6, 28, 24], fill=hexc("#a8713f"), outline=INK); d.line([7, 12, 24, 12], fill=INK, width=2); d.line([7, 18, 20, 18], fill=INK, width=2)
    save(img, "Sprites/Props/prop_sign.png", "wooden sign")
    img = Image.new("RGBA", (32, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([14, 14, 18, 60], fill=hexc("#33384a"), outline=INK); d.rectangle([8, 4, 24, 18], fill=hexc("#fff3a8"), outline=INK, width=2); d.rectangle([6, 2, 26, 5], fill=hexc("#33384a"))
    save(img, "Sprites/Props/prop_lamp.png", "street lamp")
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for (x, y, c) in ((8, 20, PINK), (16, 12, GOLD), (23, 21, hexc("#ffffff"))):
        d.line([x, y, x, y + 9], fill=hexc("#2f8a3a"), width=2); d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=c, outline=INK); d.ellipse([x - 1, y - 1, x + 1, y + 1], fill=SUN)
    save(img, "Sprites/Props/prop_flowers.png", "flower patch")
    img = Image.new("RGBA", (96, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([0, 10, 95, 14], fill=hexc("#a8713f"), outline=INK); d.rectangle([0, 20, 95, 24], fill=hexc("#a8713f"), outline=INK)
    for x in (6, 44, 82): d.rectangle([x, 4, x + 6, 30], fill=hexc("#8a5a35"), outline=INK)
    save(img, "Sprites/Props/prop_fence_h.png", "fence segment (3 tiles wide)")
    # clouds (transparent)
    for n, (w, h, blobs) in enumerate([(160, 64, [(40, 38, 22), (80, 28, 28), (120, 38, 22)]), (112, 48, [(30, 30, 16), (58, 22, 20), (86, 30, 16)]), (220, 80, [(50, 52, 26), (100, 36, 34), (160, 50, 28), (125, 54, 24)])]):
        img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        for (x, y, r) in blobs: d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 235))
        d.rectangle([blobs[0][0], h // 2, blobs[-1][0], h - 8], fill=(255, 255, 255, 235))
        save(img, "Sprites/Props/prop_cloud_%d.png" % (n + 1), "cloud, used by menu parallax")
    # dark/depression cloud with rain
    img = Image.new("RGBA", (200, 120), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for (x, y, r) in ((50, 40, 28), (95, 30, 34), (145, 42, 28)): d.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#4b5468"))
    d.rectangle([50, 40, 145, 66], fill=hexc("#4b5468"))
    for x in range(40, 160, 14): d.line([x, 72, x - 6, 108], fill=hexc("#8fb4ff"), width=2)
    save(img, "Sprites/Props/prop_raincloud.png", "personal raincloud for depression-arc mood")

def make_effects():
    # portal sheet 4 frames 64x64 (ChapterExitPortal)
    sheet = Image.new("RGBA", (256, 64), (0, 0, 0, 0))
    for f in range(4):
        img = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        for k, c in enumerate(((120, 80, 255, 80), (90, 190, 255, 140), (200, 240, 255, 220))):
            r = 28 - k * 7 + math.sin(f * math.pi / 2 + k) * 2
            d.ellipse([32 - r, 32 - r, 32 + r, 32 + r], outline=c, width=3)
        for i in range(6):
            a = f * 0.5 + i * math.pi / 3
            d.ellipse([32 + math.cos(a) * 20 - 2, 32 + math.sin(a) * 20 - 2, 32 + math.cos(a) * 20 + 2, 32 + math.sin(a) * 20 + 2], fill=WHITE)
        sheet.paste(img, (f * 64, 0))
    save(sheet, "Sprites/Effects/fx_portal_s64x64.png", "4-frame exit portal loop")
    # sun beam (warning/hazard)
    img = Image.new("RGBA", (32, 128), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for y in range(128):
        d.line([(0, y), (31, y)], fill=(255, 226, 90, int(190 * (1 - y / 128))))
    save(img, "Sprites/Effects/fx_sunbeam.png", "vertical sun beam hazard")
    # sparkle
    sheet = Image.new("RGBA", (128, 32), (0, 0, 0, 0))
    for f in range(4):
        img = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img); r = 4 + f * 3
        d.polygon([(16, 16 - r), (18, 14), (16 + r, 16), (18, 18), (16, 16 + r), (14, 18), (16 - r, 16), (14, 14)], fill=(255, 245, 160, 255 - f * 40))
        sheet.paste(img, (f * 32, 0))
    save(sheet, "Sprites/Effects/fx_sparkle_s32x32.png", "4-frame sparkle for glow-up")
    # emote bubbles 32x32 sheet: ! ? ... heart sweat
    sheet = Image.new("RGBA", (160, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(sheet)
    for i, ch in enumerate(["!", "?", "...", "<3", "zZ"]):
        x = i * 32; d.rounded_rectangle([x + 2, 2, x + 29, 22], radius=6, fill=WHITE, outline=INK); d.polygon([(x + 10, 22), (x + 16, 22), (x + 12, 29)], fill=WHITE, outline=INK)
        d.text((x + 16, 12), ch, font=font("comic", 13), fill=INK, anchor="mm")
    save(sheet, "Sprites/Effects/fx_emotes_s32x32.png", "emotes: ! ? ... <3 zZ")
    # soft shadow + vignette
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0)); ImageDraw.Draw(img).ellipse([2, 4, 61, 28], fill=(0, 0, 0, 90))
    save(img.filter(ImageFilter.GaussianBlur(2)), "Sprites/Effects/fx_shadow.png", "blob shadow")
    v = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0)); px = v.load()
    for y in range(0, 1080):
        for x in range(0, 1920, 1):
            dx = (x - 960) / 960; dy = (y - 540) / 540; r = (dx * dx + dy * dy) ** 0.5
            a = max(0, min(1, (r - 0.55) / 0.85)); px[x, y] = (0, 0, 0, int(a * 170))
    save(v, "Sprites/Effects/fx_vignette_1920x1080.png", "full-screen vignette (UI overlay)")

def make_all():
    make_characters(); make_icons(); make_props(); make_effects()

if __name__ == "__main__":
    make_all()
