"""Dialogue portraits (512x512 transparent PNG) incl. the pink dashed CapCut-box placeholder rowbanic_irl."""
from rb_common import *

N = 1024  # supersample canvas

def new():
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0)); return img, ImageDraw.Draw(img)

def star(d, cx, cy, r, fill, outline=None):
    pts = []
    for k in range(8):
        rr = r if k % 2 == 0 else r * 0.35; a = -math.pi / 2 + k * math.pi / 4
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=fill, outline=outline)

def finish(img, name, note="dialogue portrait (pixelated: 64x64 grid x8)"):
    small = img.resize((64, 64), Image.BOX)
    alpha = small.split()[3].point(lambda a: 255 if a > 110 else 0)
    rgb = small.convert("RGB").quantize(colors=28, method=Image.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    px = rgb.convert("RGBA"); px.putalpha(alpha)
    out = px.resize((512, 512), Image.NEAREST)
    save(out, "Sprites/Portraits/%s.png" % name, note)
    return out

# ----------------- ROWBANIC -----------------
def rowbanic(expr, suit=False):
    img, d = new()
    head = {"sad": hexc("#3f78b0"), "glowup": hexc("#3fb2ff")}.get(expr, BLUE)
    # body
    d.polygon([(150, 1024), (230, 800), (794, 800), (874, 1024)], fill=BLACK, outline=INK)
    if suit:
        d.polygon([(430, 800), (594, 800), (512, 910)], fill=WHITE, outline=INK)
        d.polygon([(500, 830), (524, 830), (534, 1024), (512, 1024), (490, 1024)], fill=RED, outline=INK)
        d.polygon([(496, 820), (528, 820), (520, 860), (504, 860)], fill=hexc("#ff5566"), outline=INK)
    # head w/ battlements
    d.rounded_rectangle([200, 220, 824, 820], radius=36, fill=head, outline=INK, width=18)
    for (a, b) in ((200, 360), (432, 592), (664, 824)):
        d.rectangle([a, 110, b, 240], fill=head, outline=INK, width=18)
    d.rectangle([218, 238, 806, 262], fill=lerp(head, WHITE, 0.35))
    # face mask
    d.rounded_rectangle([290, 380, 734, 760], radius=40, fill=WHITE, outline=INK, width=14)
    ey = 520
    L, Rr = 400, 624
    def eyes(rx=46, ry=64, dy=0):
        d.ellipse([L - rx, ey + dy - ry, L + rx, ey + dy + ry], fill=BLACK); d.ellipse([Rr - rx, ey + dy - ry, Rr + rx, ey + dy + ry], fill=BLACK)
    def drip(x=512, y=690, l=130):
        d.rectangle([x - 10, y, x + 10, y + l], fill=BLACK); d.ellipse([x - 16, y + l - 8, x + 16, y + l + 24], fill=BLACK)
    if expr in ("neutral",):
        eyes(); d.line([430, 690, 480, 700, 540, 686, 594, 698], fill=BLACK, width=18); drip(512, 698)
    elif expr == "smug":
        eyes(46, 40, 20); d.rectangle([L - 60, ey - 40, L + 60, ey - 10], fill=WHITE); d.rectangle([Rr - 60, ey - 50, Rr + 60, ey - 20], fill=WHITE)
        d.line([L - 60, ey - 14, L + 56, ey - 14], fill=BLACK, width=14); d.line([Rr - 56, ey - 22, Rr + 60, ey - 40], fill=BLACK, width=14)
        d.arc([420, 610, 640, 740], 10, 160, fill=BLACK, width=18); drip(590, 700, 90)
    elif expr == "panic":
        eyes(68, 90); d.ellipse([L - 10, ey - 30, L + 14, ey - 6], fill=WHITE); d.ellipse([Rr - 10, ey - 30, Rr + 14, ey - 6], fill=WHITE)
        d.ellipse([460, 640, 564, 750], fill=BLACK); d.rectangle([502, 740, 522, 800], fill=BLACK)
        for (x, y) in ((250, 330), (790, 350), (780, 560)):
            d.polygon([(x, y - 40), (x - 24, y + 10), (x + 24, y + 10)], fill=hexc("#8fd0ff"), outline=INK); d.ellipse([x - 24, y - 6, x + 24, y + 40], fill=hexc("#8fd0ff"), outline=INK)
    elif expr == "sad":
        eyes(42, 56, 30); d.line([L - 60, ey - 40, L + 50, ey - 80], fill=BLACK, width=16); d.line([Rr + 60, ey - 40, Rr - 50, ey - 80], fill=BLACK, width=16)
        d.arc([430, 670, 600, 760], 190, 350, fill=BLACK, width=18); drip(512, 700, 100)
        d.ellipse([L - 18, ey + 80, L + 18, ey + 150], fill=hexc("#8fd0ff"), outline=INK, width=4)
        # raincloud
        for (x, y, r) in ((390, 90, 56), (512, 72, 66), (640, 90, 56)): d.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#58627a"))
        d.rectangle([390, 90, 640, 130], fill=hexc("#58627a"))
        for x in range(390, 650, 56): d.line([x, 140, x - 14, 222], fill=hexc("#8fb4ff"), width=8)
    elif expr == "glowup":
        d.rectangle([300, 450, 724, 570], fill=BLACK, outline=INK, width=6); d.rectangle([505, 470, 520, 500], fill=BLACK)
        d.polygon([(330, 462), (400, 462), (350, 500)], fill=hexc("#7aa0ff")); d.polygon([(560, 462), (630, 462), (580, 500)], fill=hexc("#7aa0ff"))
        d.arc([380, 610, 650, 760], 5, 175, fill=BLACK, width=22); d.rectangle([470, 700, 560, 722], fill=WHITE)
        for (x, y, r) in ((170, 250, 48), (860, 220, 56), (150, 640, 36), (880, 600, 40), (512, 70, 40)): star(d, x, y, r, hexc("#fff3a8"), GOLD_D)
    elif expr == "shocked":
        d.ellipse([L - 66, ey - 66, L + 66, ey + 66], fill=WHITE, outline=BLACK, width=14); d.ellipse([L - 12, ey - 12, L + 12, ey + 12], fill=BLACK)
        d.ellipse([Rr - 66, ey - 66, Rr + 66, ey + 66], fill=WHITE, outline=BLACK, width=14); d.ellipse([Rr - 12, ey - 12, Rr + 12, ey + 12], fill=BLACK)
        d.ellipse([480, 650, 544, 730], fill=BLACK)
    if expr in ("neutral", "smug", "panic", "sad", "glowup", "shocked") and expr not in ("neutral", "smug", "sad"):
        pass
    return img

def rowbanic_irl():
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([34, 34, 478, 478], fill=(20, 22, 40, 120))
    # generic silhouette placeholder (NOT a real person)
    d.ellipse([186, 110, 326, 270], fill=(150, 160, 190, 190)); d.ellipse([110, 290, 402, 560], fill=(150, 160, 190, 190))
    d.text((256, 400), "FACECAM", font=font("anton", 54), fill=WHITE, anchor="mm", stroke_width=4, stroke_fill=INK)
    d.text((256, 446), "swap me with your cutout", font=font("comic", 20), fill=WHITE, anchor="mm", stroke_width=3, stroke_fill=INK)
    x0, y0, x1, y1 = 24, 24, 488, 488; dash, gap = 26, 14
    def dashed(ax, ay, bx, by):
        L = math.hypot(bx - ax, by - ay); n = int(L // (dash + gap)) + 1
        for i in range(n):
            s = i * (dash + gap); e = min(L, s + dash)
            d.line([ax + (bx - ax) * s / L, ay + (by - ay) * s / L, ax + (bx - ax) * e / L, ay + (by - ay) * e / L], fill=PINK, width=8)
    dashed(x0, y0, x1, y0); dashed(x1, y0, x1, y1); dashed(x1, y1, x0, y1); dashed(x0, y1, x0, y0)
    for (cx, cy) in ((x0, y0), (x1, y0), (x0, y1), (x1, y1), ((x0 + x1) // 2, y0), ((x0 + x1) // 2, y1), (x0, (y0 + y1) // 2), (x1, (y0 + y1) // 2)):
        d.ellipse([cx - 11, cy - 11, cx + 11, cy + 11], fill=WHITE, outline=PINK, width=4)
    d.line([256, y0, 256, 2], fill=PINK, width=5); d.ellipse([245, -4, 267, 14], fill=WHITE, outline=PINK, width=4)
    save(img, "Sprites/Portraits/rowbanic_irl.png", "PLACEHOLDER: pink dashed CapCut-style box for the real facecam cutout (replace art, keep name)")
    return img

# ----------------- OTHERS -----------------
def rob(expr):
    img, d = new()
    d.polygon([(190, 1024), (250, 820), (774, 820), (834, 1024)], fill=hexc("#e8e8f0"), outline=INK)
    d.rounded_rectangle([230, 230, 794, 830], radius=120, fill=WHITE, outline=INK, width=18)
    if expr == "neutral":
        d.ellipse([360, 470, 410, 530], fill=BLACK); d.ellipse([614, 470, 664, 530], fill=BLACK); d.line([450, 650, 574, 650], fill=BLACK, width=16)
    elif expr == "hype":
        d.arc([340, 440, 440, 540], 200, 340, fill=BLACK, width=18); d.arc([584, 440, 684, 540], 200, 340, fill=BLACK, width=18)
        d.pieslice([410, 590, 614, 760], 0, 180, fill=BLACK, outline=BLACK); d.rectangle([440, 598, 584, 625], fill=WHITE)
        for (x, y) in ((140, 260), (880, 300)): star(d, x, y, 52, hexc("#fff3a8"), GOLD_D)
    elif expr == "worried":
        d.ellipse([360, 480, 410, 540], fill=BLACK); d.ellipse([614, 480, 664, 540], fill=BLACK)
        d.line([330, 440, 430, 410], fill=BLACK, width=14); d.line([694, 440, 594, 410], fill=BLACK, width=14); d.arc([440, 650, 584, 740], 190, 350, fill=BLACK, width=16)
    return img

def seek(expr):
    img, d = new()
    d.ellipse([130, 260, 894, 940], fill=BLACK, outline=INK, width=10); d.rectangle([130, 600, 894, 930], fill=BLACK)
    for x in (170, 330, 500, 670, 800): d.rectangle([x, 920, x + 70, 1000 + (x * 7) % 24], fill=BLACK)
    for i in range(9):
        a = math.pi * (1.02 + i * 0.12); x = 512 + math.cos(a) * 430; y = 380 + math.sin(a) * 280
        d.ellipse([x - 28, y - 28, x + 28, y + 28], fill=hexc("#59e06a"), outline=hexc("#1c7a2f"), width=6)
    d.ellipse([300, 380, 724, 760], fill=WHITE, outline=INK, width=12)
    if expr == "neutral":
        d.ellipse([440, 470, 600, 690], fill=INK); d.ellipse([472, 500, 512, 540], fill=WHITE)
    else:
        d.ellipse([430, 520, 610, 700], fill=hexc("#b01020")); d.ellipse([480, 560, 560, 650], fill=INK)
        d.line([290, 360, 512, 450], fill=INK, width=30); d.line([734, 360, 512, 450], fill=INK, width=30)
        for x in range(380, 650, 45): d.line([x, 750, x + 20, 800], fill=WHITE, width=10)
    return img

def sun(expr):
    img, d = new()
    for i in range(16):
        a = i * math.pi / 8; d.polygon([(512 + math.cos(a - .09) * 360, 512 + math.sin(a - .09) * 360), (512 + math.cos(a) * 500, 512 + math.sin(a) * 500), (512 + math.cos(a + .09) * 360, 512 + math.sin(a + .09) * 360)], fill=SUN_D)
    d.ellipse([160, 160, 864, 864], fill=SUN, outline=SUN_D, width=16); d.ellipse([240, 220, 440, 380], fill=hexc("#fff3a8"))
    if expr == "smug":
        d.rounded_rectangle([250, 400, 480, 520], radius=30, fill=INK); d.rounded_rectangle([544, 400, 774, 520], radius=30, fill=INK); d.rectangle([480, 430, 544, 452], fill=INK)
        d.arc([330, 560, 700, 760], 15, 165, fill=INK, width=24); d.polygon([(360, 650), (400, 690), (360, 700)], fill=WHITE)
        d.rectangle([280, 420, 330, 440], fill=hexc("#8ad0ff")); d.rectangle([574, 420, 624, 440], fill=hexc("#8ad0ff"))
    elif expr == "angry":
        d.rounded_rectangle([250, 420, 480, 520], radius=30, fill=INK); d.rounded_rectangle([544, 420, 774, 520], radius=30, fill=INK); d.rectangle([480, 440, 544, 462], fill=INK)
        d.line([240, 350, 470, 420], fill=INK, width=28); d.line([784, 350, 554, 420], fill=INK, width=28)
        d.rectangle([380, 620, 650, 740], fill=INK); d.rectangle([400, 640, 630, 670], fill=WHITE)
        d.line([260, 220, 200, 120], fill=RED, width=14); d.line([770, 220, 830, 120], fill=RED, width=14)
    else:  # sad
        d.ellipse([280, 410, 380, 520], fill=INK); d.ellipse([644, 410, 744, 520], fill=INK)
        d.line([250, 370, 380, 340], fill=INK, width=18); d.line([774, 370, 644, 340], fill=INK, width=18)
        d.arc([360, 640, 660, 760], 190, 350, fill=INK, width=22); d.ellipse([300, 540, 340, 620], fill=hexc("#8fd0ff"), outline=INK, width=4)
    return img

def mina(expr):
    img, d = new()
    d.polygon([(160, 1024), (230, 820), (794, 820), (864, 1024)], fill=hexc("#a98bd9"), outline=INK)
    d.line([440, 830, 440, 960], fill=WHITE, width=10); d.line([584, 830, 584, 960], fill=WHITE, width=10)
    d.rounded_rectangle([250, 210, 774, 820], radius=110, fill=hexc("#4a2f27"), outline=INK, width=16)
    d.rounded_rectangle([300, 330, 724, 810], radius=100, fill=hexc("#f1c9a5"), outline=INK, width=12)
    d.pieslice([280, 220, 744, 560], 180, 360, fill=hexc("#4a2f27")); d.polygon([(300, 330), (512, 460), (724, 330)], fill=hexc("#4a2f27"))
    if expr == "happy":
        d.arc([380, 480, 470, 540], 200, 340, fill=INK, width=14); d.arc([554, 480, 644, 540], 200, 340, fill=INK, width=14)
        d.pieslice([430, 620, 594, 740], 0, 180, fill=hexc("#8a2f3a"), outline=INK, width=6); d.ellipse([340, 580, 400, 620], fill=hexc("#ff9bb5")); d.ellipse([624, 580, 684, 620], fill=hexc("#ff9bb5"))
    elif expr == "awkward":
        d.ellipse([385, 480, 435, 540], fill=INK); d.ellipse([589, 480, 639, 540], fill=INK); d.line([440, 690, 584, 680], fill=INK, width=14)
        d.polygon([(760, 380), (736, 430), (784, 430)], fill=hexc("#8fd0ff"), outline=INK)
    else:  # chatbot glitch
        d.rectangle([380, 470, 440, 520], fill=hexc("#3ee0ff")); d.rectangle([584, 470, 644, 520], fill=hexc("#3ee0ff")); d.rectangle([450, 660, 574, 690], fill=INK)
        for y in range(230, 820, 60): d.rectangle([250, y, 774, y + 6], fill=(60, 220, 255, 90))
        d.rounded_rectangle([60, 90, 260, 190], radius=24, fill=WHITE, outline=INK, width=8); d.text((160, 140), "beep", font=font("comic", 44), fill=INK, anchor="mm")
    return img

def noob(expr="neutral"):
    img, d = new()
    d.rectangle([220, 760, 804, 1024], fill=hexc("#2f66d0"), outline=INK, width=12); d.rectangle([130, 770, 230, 1024], fill=hexc("#ffd84a"), outline=INK, width=10); d.rectangle([794, 770, 894, 1024], fill=hexc("#ffd84a"), outline=INK, width=10)
    d.rounded_rectangle([250, 240, 774, 780], radius=70, fill=hexc("#ffd84a"), outline=INK, width=16)
    d.ellipse([370, 450, 430, 520], fill=INK); d.ellipse([594, 450, 654, 520], fill=INK); d.arc([400, 560, 624, 700], 20, 160, fill=INK, width=16)
    return img

def chat(expr="neutral"):
    img, d = new()
    d.rounded_rectangle([160, 220, 864, 760], radius=110, fill=hexc("#6fb7ff"), outline=INK, width=16); d.polygon([(300, 750), (400, 750), (300, 880)], fill=hexc("#6fb7ff"), outline=INK)
    for x in (360, 512, 664): d.ellipse([x - 28, 470 - 28, x + 28, 470 + 28], fill=WHITE, outline=INK, width=6)
    return img

def make_all():
    import gen_rowbanic; gen_rowbanic.make_portraits()
    rowbanic_irl()
    for e in ("neutral", "hype", "worried"): finish(rob(e), "rob_%s" % e)
    for e in ("neutral", "angry"): finish(seek(e), "seek_%s" % e)
    for e in ("smug", "angry", "sad"): finish(sun(e), "sun_%s" % e)
    for e in ("happy", "awkward", "chatbot"): finish(mina(e), "mina_%s" % e)
    finish(noob(), "slap_noob_neutral"); finish(chat(), "chat_neutral")

if __name__ == "__main__": make_all()
