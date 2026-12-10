"""Backgrounds (.jpg), skyboxes (.jpg), parallax layers (.png), chapter thumbnails (.jpg, 1920x1080 with safe-area margins)."""
from rb_common import *
import gen_portraits as P

PW, PH, SC = 480, 270, 4   # pixel canvas -> x4 = 1920x1080

def bands(top, bottom, n=14, size=(PW, PH), y0=0, y1=None):
    img = Image.new("RGB", size); d = ImageDraw.Draw(img); y1 = y1 or size[1]
    for i in range(n):
        c = lerp(top, bottom, i / (n - 1)); a = y0 + (y1 - y0) * i // n; b = y0 + (y1 - y0) * (i + 1) // n
        d.rectangle([0, a, size[0], b], fill=c)
    return img

def px_cloud(d, x, y, s, col=(255, 255, 255), shade=(214, 232, 255)):
    for (dx, dy, w, h) in ((0, 6, 36, 8), (6, 2, 14, 8), (16, 0, 18, 10), (28, 4, 14, 8), (-4, 8, 44, 4)):
        d.rectangle([x + dx * s, y + dy * s, x + (dx + w) * s, y + (dy + h) * s], fill=col)
    d.rectangle([x - 4 * s, y + 10 * s, x + 40 * s, y + 12 * s], fill=shade)

def hills(d, base, amp, col, seed, step=8, w=PW, h=PH):
    rnd = random.Random(seed); ph = [rnd.random() * 6 for _ in range(3)]
    for x in range(0, w, 1):
        y = base + math.sin(x / (30 + ph[0] * 4) + ph[1]) * amp + math.sin(x / 11 + ph[2]) * amp * 0.3
        d.line([x, int(y), x, h], fill=col)

def grass_strip(d, y0, w=PW, h=PH, c1=hexc("#58b447"), c2=hexc("#4aa13c"), c3=hexc("#6fcb5a"), seed=1):
    rnd = random.Random(seed); d.rectangle([0, y0, w, h], fill=c1)
    d.rectangle([0, y0, w, y0 + 2], fill=c3); d.rectangle([0, y0 + 3, w, y0 + 4], fill=c2)
    for _ in range(int((h - y0) * w / 40)):
        x, y = rnd.randrange(w), rnd.randrange(y0 + 5, h); d.rectangle([x, y, x + rnd.choice((1, 2)), y], fill=rnd.choice((c2, c3)))

def px_tree(d, x, base, s=1, leaf=hexc("#3f9f45"), leaf_d=hexc("#1d5a24")):
    d.rectangle([x - 2 * s, base - 14 * s, x + 2 * s, base], fill=hexc("#7a4b2a"))
    for (dx, dy, r) in ((0, -26, 11), (-8, -18, 8), (8, -18, 8), (0, -18, 9)):
        d.ellipse([x + (dx - r) * s, base + (dy - r) * s, x + (dx + r) * s, base + (dy + r) * s], fill=leaf, outline=leaf_d)

def px_house(d, x, base, w=40, h=26, wall=hexc("#e4e8f4"), roof=hexc("#4a6fa5")):
    d.rectangle([x, base - h, x + w, base], fill=wall, outline=INK)
    d.polygon([(x - 3, base - h), (x + w // 2, base - h - 14), (x + w + 3, base - h)], fill=roof, outline=INK)
    d.rectangle([x + w // 2 - 4, base - 14, x + w // 2 + 4, base], fill=hexc("#8a5a35")); d.rectangle([x + 4, base - 18, x + 12, base - 10], fill=hexc("#9fdcff")); d.rectangle([x + w - 12, base - 18, x + w - 4, base - 10], fill=hexc("#9fdcff"))

def up(img): return img.resize((PW * SC, PH * SC), Image.NEAREST)

def rain(d, seed, n=160, col=(150, 180, 255)):
    rnd = random.Random(seed)
    for _ in range(n):
        x, y = rnd.randrange(PW), rnd.randrange(PH - 40); d.line([x, y, x - 2, y + 6], fill=col)

# ------------------------------ chapter / menu backgrounds -----------------------------
def bg_menu(night=False):
    img = bands(hexc("#101a4a") if night else hexc("#3f8ae8"), hexc("#4a3a8a") if night else hexc("#bfe6ff"), 16); d = ImageDraw.Draw(img)
    rnd = random.Random(5)
    if night:
        for _ in range(110): x, y = rnd.randrange(PW), rnd.randrange(150); d.point((x, y), fill=WHITE if rnd.random() > .3 else hexc("#a8b8ff"))
        d.ellipse([380, 28, 420, 68], fill=hexc("#fff3b0")); d.ellipse([392, 22, 430, 60], fill=hexc("#101a4a" if False else "#1b2563"))
    else:
        d.ellipse([60, 26, 96, 62], fill=SUN); d.ellipse([54, 20, 102, 68], outline=hexc("#ffe98a"))
        for (x, y, s) in ((120, 40, 2), (250, 70, 3), (360, 30, 2), (430, 80, 2)): px_cloud(d, x, y, s)
    hills(d, 170, 14, hexc("#2c5aa0") if night else hexc("#7fc3e8"), 1); hills(d, 185, 12, hexc("#1f3f6e") if night else hexc("#5fb06a"), 2)
    grass_strip(d, 214, c1=hexc("#2f6a3a") if night else hexc("#58b447"), c2=hexc("#285a31") if night else hexc("#4aa13c"), c3=hexc("#3f8a4a") if night else hexc("#6fcb5a"))
    return up(img)

def bg_ch00_home():
    img = Image.new("RGB", (PW, PH), hexc("#8c6bb0")); d = ImageDraw.Draw(img)
    d.rectangle([0, 0, PW, 170], fill=hexc("#9a7bc4")); 
    for x in range(0, PW, 24): d.line([x, 0, x, 170], fill=hexc("#8e6fb8"))
    d.rectangle([0, 170, PW, PH], fill=hexc("#b87c46")); 
    for y in range(170, PH, 14): d.line([0, y, PW, y], fill=hexc("#8a5a2d"))
    d.rectangle([60, 30, 140, 110], fill=hexc("#9fdcff"), outline=INK, width=2); d.line([100, 30, 100, 110], fill=INK, width=2); d.line([60, 70, 140, 70], fill=INK, width=2)
    d.ellipse([70, 40, 90, 60], fill=SUN)
    d.rectangle([200, 100, 330, 168], fill=hexc("#2a2f52"), outline=INK, width=2)  # desk
    d.rectangle([225, 62, 305, 106], fill=hexc("#10162e"), outline=INK, width=2); d.rectangle([229, 66, 301, 102], fill=hexc("#5fb8ff")); d.rectangle([250, 106, 280, 112], fill=INK)
    for (x, y, c) in ((360, 40, PINK), (392, 52, GOLD), (424, 36, hexc("#7ee29a"))): d.rectangle([x, y, x + 22, y + 30], fill=c, outline=INK)
    d.rectangle([340, 120, 440, 168], fill=hexc("#3a67c8"), outline=INK, width=2); d.rectangle([340, 108, 440, 124], fill=hexc("#f6f6fa"), outline=INK)
    return up(img)

def bg_ch01_town():
    img = bands(hexc("#4a9af0"), hexc("#d4efff"), 14); d = ImageDraw.Draw(img)
    for (x, y, s) in ((30, 30, 2), (200, 50, 3), (350, 24, 2)): px_cloud(d, x, y, s)
    hills(d, 150, 10, hexc("#8cc8e8"), 3); hills(d, 172, 8, hexc("#6bb872"), 4)
    grass_strip(d, 200)
    for x, c in ((30, hexc("#e4e8f4")), (110, hexc("#f4d9b0")), (350, hexc("#e4e8f4"))): px_house(d, x, 205, 44, 28, c)
    # cafe
    d.rectangle([220, 168, 300, 205], fill=hexc("#f0d9b5"), outline=INK); d.polygon([(214, 168), (260, 144), (306, 168)], fill=hexc("#b8473a"), outline=INK); d.rectangle([248, 182, 272, 205], fill=hexc("#8a5a35"), outline=INK)
    d.rectangle([232, 176, 244, 190], fill=hexc("#9fdcff"), outline=INK); d.rectangle([276, 176, 288, 190], fill=hexc("#9fdcff"), outline=INK)
    for x in (10, 90, 190, 320, 410, 455): px_tree(d, x, 206 + (x % 3) * 3, 1)
    return up(img)

def bg_ch02_sun():
    img = bands(hexc("#ff9a3c"), hexc("#ffe27a"), 16); d = ImageDraw.Draw(img)
    cx, cy = 240, 95
    for i in range(24):
        a = i * math.pi / 12; d.polygon([(cx + math.cos(a - .07) * 70, cy + math.sin(a - .07) * 70), (cx + math.cos(a) * 190, cy + math.sin(a) * 190), (cx + math.cos(a + .07) * 70, cy + math.sin(a + .07) * 70)], fill=hexc("#ffc24a"))
    d.ellipse([cx - 62, cy - 62, cx + 62, cy + 62], fill=SUN, outline=SUN_D, width=3)
    d.rectangle([cx - 38, cy - 6, cx - 6, cy + 6], fill=INK); d.rectangle([cx + 6, cy - 6, cx + 38, cy + 6], fill=INK); d.rectangle([cx - 6, cy - 3, cx + 6, cy], fill=INK)
    d.arc([cx - 30, cy + 8, cx + 30, cy + 44], 15, 165, fill=INK, width=3)
    hills(d, 170, 9, hexc("#d98a3a"), 5); grass_strip(d, 196, c1=hexc("#7fb83a"), c2=hexc("#6ba22f"), c3=hexc("#9ad24a"))
    rnd = random.Random(9)
    for _ in range(40): x, y = rnd.randrange(PW), rnd.randrange(204, PH - 4); d.rectangle([x, y, x + 2, y + 2], fill=rnd.choice((WHITE, PINK, GOLD)))
    return up(img)

def bg_ch03_void():
    img = bands(hexc("#07070f"), hexc("#241a40"), 16); d = ImageDraw.Draw(img); rnd = random.Random(33)
    for _ in range(70): x, y = rnd.randrange(PW), rnd.randrange(150); d.point((x, y), fill=hexc("#7a7aa8"))
    for i in range(14):
        a = math.pi * (1.03 + i * 0.065); x = 240 + math.cos(a) * 150; y = 130 + math.sin(a) * 90; d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=hexc("#59e06a"), outline=hexc("#1c7a2f"))
    d.ellipse([170, 70, 310, 190], fill=WHITE, outline=INK, width=3); d.ellipse([222, 92, 262, 172], fill=INK); d.ellipse([230, 104, 240, 116], fill=WHITE)
    d.rectangle([0, 200, PW, PH], fill=hexc("#10101c"))
    for x in range(0, PW, 32): d.line([x, 200, x - 20, PH], fill=hexc("#1c1c30"))
    return up(img)

def bg_ch04(kind):
    if kind == "dusk":
        img = bands(hexc("#3a3f58"), hexc("#7a7f98"), 14)
    else:
        img = bands(hexc("#ff8a5c"), hexc("#ffe9a8"), 16)
    d = ImageDraw.Draw(img)
    if kind == "dusk":
        for (x, y, s) in ((20, 20, 3), (170, 40, 3), (330, 16, 3), (420, 50, 2)): px_cloud(d, x, y, s, (92, 98, 122), (70, 76, 100))
        hills(d, 172, 12, hexc("#4a5068"), 6); grass_strip(d, 204, c1=hexc("#33503a"), c2=hexc("#2a4430"), c3=hexc("#3d5f45")); rain(d, 4)
    else:
        d.ellipse([200, 130, 280, 210], fill=hexc("#fff3a8")); d.ellipse([212, 142, 268, 198], fill=SUN)
        for i in range(18):
            a = i * math.pi / 9; d.line([240 + math.cos(a) * 52, 170 + math.sin(a) * 52, 240 + math.cos(a) * 140, 170 + math.sin(a) * 140], fill=hexc("#ffd27a"))
        for (x, y, s) in ((40, 40, 2), (370, 56, 3)): px_cloud(d, x, y, s, hexc("#fff0e0"), hexc("#ffc8a0"))
        hills(d, 176, 10, hexc("#e0885a"), 7); grass_strip(d, 200, c1=hexc("#7fc84a"), c2=hexc("#6ab63c"), c3=hexc("#a0e060"))
        rnd = random.Random(2)
        for _ in range(50): x, y = rnd.randrange(PW), rnd.randrange(208, PH - 3); d.rectangle([x, y, x + 2, y + 2], fill=rnd.choice((WHITE, PINK, GOLD)))
    return up(img)

# ------------------------------ skyboxes (2048x1024 equirect-style) -----------------------------
def sky(kind):
    W, H = 512, 256
    tops = {"day": (hexc("#2f78e0"), hexc("#bfe6ff")), "dusk": (hexc("#3a2a6a"), hexc("#ff9a5c")), "night": (hexc("#050a24"), hexc("#2a2e6a")),
            "overcast": (hexc("#4a5068"), hexc("#9aa0b8")), "sunrise": (hexc("#6a8ae8"), hexc("#ffd8a0"))}
    img = bands(tops[kind][0], tops[kind][1], 20, (W, H)); d = ImageDraw.Draw(img); rnd = random.Random(hash(kind) & 0xffff)
    if kind == "night":
        for _ in range(260): d.point((rnd.randrange(W), rnd.randrange(170)), fill=WHITE if rnd.random() > .35 else hexc("#9fb0ff"))
        d.ellipse([360, 40, 400, 80], fill=hexc("#fff3b0")); d.ellipse([372, 34, 412, 74], fill=hexc("#0c1238"))
    else:
        col, sh = ((255, 255, 255), (214, 232, 255)) if kind in ("day", "sunrise") else ((92, 98, 122), (70, 76, 100)) if kind == "overcast" else ((255, 214, 190), (230, 150, 150))
        for _ in range(9): px_cloud(d, rnd.randrange(W), rnd.randrange(30, 150), rnd.choice((2, 3)), col, sh)
        if kind == "day": d.ellipse([90, 60, 126, 96], fill=SUN)
        if kind == "sunrise": d.ellipse([220, 160, 290, 230], fill=SUN)
        if kind == "dusk": d.ellipse([200, 170, 250, 220], fill=hexc("#ffdf8a"))
    return img.resize((2048, 1024), Image.NEAREST)

# ------------------------------ parallax layers (png) -----------------------------
def parallax():
    # tileable horizontally: use periodic functions with period 480
    def layer(name, base, amp, col, seed):
        img = Image.new("RGBA", (PW, PH), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        for x in range(PW):
            y = base + math.sin(x * 2 * math.pi / PW * 2 + seed) * amp + math.sin(x * 2 * math.pi / PW * 5 + seed * 2) * amp * 0.3
            d.line([x, int(y), x, PH], fill=col)
        save(img.resize((PW * SC, PH * SC), Image.NEAREST), "Backgrounds/Parallax/par_%s.png" % name, "tileable horizontally, 1920x1080")
    layer("hills_far_day", 170, 14, hexc("#7fc3e8"), 1); layer("hills_near_day", 190, 12, hexc("#5fb06a"), 2)
    layer("hills_far_night", 170, 14, hexc("#2c5aa0"), 1); layer("hills_near_night", 190, 12, hexc("#1f3f6e"), 2)
    img = Image.new("RGBA", (PW, PH), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for (x, y, s) in ((20, 20, 2), (150, 60, 3), (300, 30, 2), (400, 80, 3)): px_cloud(d, x, y, s)
    save(img.resize((PW * SC, PH * SC), Image.NEAREST), "Backgrounds/Parallax/par_clouds.png", "cloud layer (tileable horizontally)")
    g = Image.new("RGBA", (PW, 60), (0, 0, 0, 0)); gd = ImageDraw.Draw(g); grass_strip(gd, 0, PW, 60, seed=3)
    save(g.resize((PW * SC, 60 * SC), Image.NEAREST), "Backgrounds/Parallax/par_grass_floor_day.png", "grass floor strip, tile horizontally")
    g = Image.new("RGBA", (PW, 60), (0, 0, 0, 0)); gd = ImageDraw.Draw(g); grass_strip(gd, 0, PW, 60, c1=hexc("#2f6a3a"), c2=hexc("#285a31"), c3=hexc("#3f8a4a"), seed=3)
    save(g.resize((PW * SC, 60 * SC), Image.NEAREST), "Backgrounds/Parallax/par_grass_floor_night.png", "grass floor strip (night), tile horizontally")

# ------------------------------ THUMBNAILS -----------------------------
SAFE_X, SAFE_Y = 96, 54  # 5% title-safe margin on 1920x1080

def paste_c(img, p, cx, cy, size):
    p = p.resize((size, size), Image.NEAREST); img.alpha_composite(p, (int(cx - size / 2), int(cy - size / 2)))

def big_text(img, xy, text, size, fill, stroke=INK, sw=10, fnt="anton", anchor="la", rot=0):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    d.text(xy, text, font=font(fnt, size), fill=fill, stroke_width=sw, stroke_fill=stroke, anchor=anchor)
    if rot: layer = layer.rotate(rot, center=xy, resample=Image.BICUBIC)
    img.alpha_composite(layer)

def speech(img, box, text, tail, size=56):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    d.rounded_rectangle(box, radius=40, fill=WHITE, outline=INK, width=8); d.polygon([tail, (box[0] + 100, box[3] - 4), (box[0] + 190, box[3] - 4)], fill=WHITE, outline=INK)
    d.rectangle([box[0] + 101, box[3] - 8, box[0] + 189, box[3] + 2], fill=WHITE)
    d.text(((box[0] + box[2]) / 2, (box[1] + box[3]) / 2), text, font=font("comic", size), fill=INK, anchor="mm", align="center")
    img.alpha_composite(layer)

def thumb_base(bg):
    return bg.convert("RGBA")

def make_thumbs():
    port = lambda n: Image.open(os.path.join(ART, "Sprites", "Portraits", n + ".png")).convert("RGBA")
    # ch00
    t = thumb_base(bg_ch00_home()); P.finish
    paste_c(t, port("rowbanic_panic"), 1480, 600, 820)
    big_text(t, (SAFE_X + 20, SAFE_Y + 40), "PROLOGUE", 120, GOLD, sw=12)
    big_text(t, (SAFE_X + 20, SAFE_Y + 170), "WEEK REPLACEMENT?!", 112, WHITE, sw=12)
    big_text(t, (SAFE_X + 20, 820), "A NEW SERIES STARTS NOW", 70, hexc("#8fd0ff"), sw=9, fnt="comic")
    save(t, "Backgrounds/Thumbnails/thumb_ch00_prologue.jpg", "1920x1080 chapter thumbnail, text inside 5% safe area")
    # ch01
    t = thumb_base(bg_ch01_town()); t.alpha_composite(Image.new("RGBA", t.size, (0, 0, 0, 60)))
    paste_c(t, port("rowbanic_suit"), 520, 720, 800); paste_c(t, port("mina_chatbot"), 1440, 720, 740)
    big_text(t, (SAFE_X + 10, SAFE_Y + 10), "ROWBANIC IS DUMB", 150, WHITE, sw=14)
    big_text(t, (SAFE_X + 10, SAFE_Y + 175), "OPERATION: GET A GIRLFRIEND", 70, RED, sw=10, fnt="comic")
    big_text(t, (960, 930), "...IS SHE EVEN REAL??", 84, GOLD, sw=11, anchor="mm", rot=-3)
    save(t, "Backgrounds/Thumbnails/thumb_ch01_girlfriend_quest.jpg", "1920x1080 chapter thumbnail")
    # ch02
    t = thumb_base(bg_ch02_sun()); paste_c(t, port("sun_smug"), 1340, 540, 980); paste_c(t, port("rowbanic_panic"), 460, 650, 700)
    speech(t, (SAFE_X + 20, SAFE_Y + 20, 880, 330), "PAY THE\nSUN TAX!!", (540, 400), 78)
    big_text(t, (SAFE_X + 10, 840), "HELD HOSTAGE BY THE SUN", 108, WHITE, sw=14)
    save(t, "Backgrounds/Thumbnails/thumb_ch02_sun_hostage.jpg", "1920x1080 chapter thumbnail")
    # ch03
    t = thumb_base(bg_ch03_void()); paste_c(t, port("rob_hype"), 460, 590, 780); paste_c(t, port("seek_angry"), 1440, 590, 820)
    big_text(t, (960, 450), "VS", 380, hexc("#ff9a1f"), sw=20, anchor="mm", fnt="black")
    big_text(t, (960, 130), "THE CONFRONTATION", 120, WHITE, sw=14, anchor="mm")
    big_text(t, (SAFE_X + 20, 900), "ROB", 130, WHITE, sw=14, fnt="black"); big_text(t, (1824 - 20, 900), "SEEK", 130, hexc("#7dff8c"), sw=14, fnt="black", anchor="ra")
    save(t, "Backgrounds/Thumbnails/thumb_ch03_confrontation.jpg", "1920x1080 chapter thumbnail")
    # ch04  (split: sad -> glowup)
    t = thumb_base(bg_ch04("dusk")); r = bg_ch04("sunrise").convert("RGBA")
    mask = Image.new("L", t.size, 0); ImageDraw.Draw(mask).polygon([(1100, 0), (1920, 0), (1920, 1080), (780, 1080)], fill=255)
    t.paste(r, (0, 0), mask)
    d = ImageDraw.Draw(t); d.line([(1100, 0), (780, 1080)], fill=WHITE, width=10)
    paste_c(t, port("rowbanic_sad"), 470, 600, 780); paste_c(t, port("rowbanic_glowup"), 1430, 600, 780)
    big_text(t, (SAFE_X + 10, SAFE_Y), "THE DEPRESSION ARC", 150, WHITE, sw=14)
    big_text(t, (SAFE_X + 10, 900), "FINALE", 150, GOLD, sw=14, fnt="black")
    big_text(t, (1824, 930), "GLOW-UP LOADING...", 70, WHITE, sw=10, anchor="ra", fnt="comic")
    save(t, "Backgrounds/Thumbnails/thumb_ch04_depression_finale.jpg", "1920x1080 chapter thumbnail")
    # safe-area guide overlay
    g = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0)); gd = ImageDraw.Draw(g)
    gd.rectangle([SAFE_X, SAFE_Y, 1920 - SAFE_X, 1080 - SAFE_Y], outline=(255, 60, 60, 255), width=4)
    gd.text((SAFE_X + 10, SAFE_Y + 6), "TITLE-SAFE (5% margin)", font=font("comic", 30), fill=(255, 60, 60, 255))
    save(g, "Backgrounds/Thumbnails/_safe_area_guide_1920x1080.png", "overlay for QA; do not ship in build")

def make_all():
    save(bg_menu(False), "Backgrounds/bg_menu_day.jpg", "main-menu background (day)")
    save(bg_menu(True), "Backgrounds/bg_menu_night.jpg", "main-menu background (night)")
    save(bg_ch00_home(), "Backgrounds/bg_ch00_home.jpg", "prologue backdrop")
    save(bg_ch01_town(), "Backgrounds/bg_ch01_town_day.jpg", "chapter 1 backdrop")
    save(bg_ch02_sun(), "Backgrounds/bg_ch02_sun_field.jpg", "chapter 2 backdrop")
    save(bg_ch03_void(), "Backgrounds/bg_ch03_void_arena.jpg", "chapter 3 backdrop")
    save(bg_ch04("dusk"), "Backgrounds/bg_ch04_storm_dusk.jpg", "chapter 4 opening backdrop")
    save(bg_ch04("sunrise"), "Backgrounds/bg_ch04_sunrise_glowup.jpg", "chapter 4 ending backdrop")
    for k in ("day", "dusk", "night", "overcast", "sunrise"): save(sky(k), "Skyboxes/sky_%s.jpg" % k, "2048x1024 panoramic sky")
    parallax(); make_thumbs()

if __name__ == "__main__": make_all()
