"""Tileset, UI kit, mobile controls, logo."""
from rb_common import *
import json

# ---------------- TILESET ----------------
TILE_NAMES = ["grass_a","grass_b","grass_flowers","dirt_path","stone_floor","wood_floor","water_a","water_b",
              "wall_top","wall_brick","hedge","sand","cafe_checker_a","cafe_checker_b","carpet_red","void_dark",
              "grass_dark_a","grass_dark_b","path_dark","stone_cracked","bush_wall","cliff_edge","scorched_ground","sun_tile",
              "grass_edge_n","grass_edge_s","grass_edge_e","grass_edge_w","stairs","door_mat","rug_blue","glow_floor"]

def noise_tile(base, spots, seed, n=26, size=32):
    rnd = random.Random(seed)
    img = Image.new("RGBA", (size, size), base); d = ImageDraw.Draw(img)
    for _ in range(n):
        x, y = rnd.randrange(size - 2), rnd.randrange(size - 2); c = rnd.choice(spots)
        d.rectangle([x, y, x + rnd.choice((1, 2)), y + rnd.choice((1, 2))], fill=c)
    return img

def make_tile(name, idx):
    S = 32
    G = hexc("#58b447"); G2 = hexc("#4aa13c"); G3 = hexc("#6fcb5a")
    if name == "grass_a": return noise_tile(G, [G2, G3], 1)
    if name == "grass_b": return noise_tile(G, [G2, G3, hexc("#3f9235")], 2, 34)
    if name == "grass_flowers":
        img = noise_tile(G, [G2, G3], 3); d = ImageDraw.Draw(img)
        for (x, y, c) in ((6, 7, WHITE), (21, 12, PINK), (12, 23, GOLD), (26, 26, WHITE)):
            d.rectangle([x, y, x + 2, y + 2], fill=c); d.point((x + 1, y + 1), fill=SUN_D)
        return img
    if name == "dirt_path": return noise_tile(hexc("#c79a63"), [hexc("#b3854f"), hexc("#d8ad78")], 4, 34)
    if name == "stone_floor":
        img = noise_tile(hexc("#9aa1b3"), [hexc("#8890a3"), hexc("#adb4c4")], 5); d = ImageDraw.Draw(img)
        d.line([0, 15, 31, 15], fill=hexc("#6f7689")); d.line([15, 0, 15, 15], fill=hexc("#6f7689")); d.line([7, 16, 7, 31], fill=hexc("#6f7689")); d.line([23, 16, 23, 31], fill=hexc("#6f7689")); return img
    if name == "wood_floor":
        img = Image.new("RGBA", (S, S), hexc("#b87c46")); d = ImageDraw.Draw(img)
        for y in range(0, 32, 8): d.line([0, y, 31, y], fill=hexc("#8a5a2d")); d.line([(y * 3) % 28 + 2, y, (y * 3) % 28 + 2, y + 7], fill=hexc("#9b6a38"))
        return img
    if name in ("water_a", "water_b"):
        img = Image.new("RGBA", (S, S), hexc("#3a8fe0")); d = ImageDraw.Draw(img); o = 0 if name == "water_a" else 8
        for y in (6, 16, 26): d.line([4 + o, y, 12 + o, y], fill=hexc("#7cc4ff"), width=1); d.line([18 - o // 2, y + 3, 27 - o // 2, y + 3], fill=hexc("#5aaaf0"))
        return img
    if name == "wall_top": return noise_tile(hexc("#2b2d42"), [hexc("#34374f"), hexc("#23253a")], 6)
    if name == "wall_brick":
        img = Image.new("RGBA", (S, S), hexc("#a8473a")); d = ImageDraw.Draw(img)
        for r, y in enumerate(range(0, 32, 8)):
            d.line([0, y, 31, y], fill=hexc("#6d2c24"))
            for x in range((r % 2) * 8, 32, 16): d.line([x, y, x, y + 7], fill=hexc("#6d2c24"))
        return img
    if name == "hedge": return noise_tile(hexc("#2f7d37"), [hexc("#256b2e"), hexc("#3f9f45")], 7, 50)
    if name == "sand": return noise_tile(hexc("#ecd9a0"), [hexc("#e0c888"), hexc("#f6e8b9")], 8)
    if name in ("cafe_checker_a", "cafe_checker_b"):
        img = Image.new("RGBA", (S, S)); d = ImageDraw.Draw(img); sw = name.endswith("b")
        for i in range(2):
            for j in range(2): d.rectangle([i * 16, j * 16, i * 16 + 15, j * 16 + 15], fill=hexc("#f4ead2") if (i + j + sw) % 2 == 0 else hexc("#6b3f22"))
        return img
    if name == "carpet_red":
        img = Image.new("RGBA", (S, S), hexc("#a8283a")); d = ImageDraw.Draw(img); d.rectangle([2, 2, 29, 29], outline=GOLD, width=1); return img
    if name == "void_dark": return noise_tile(hexc("#0c0c16"), [hexc("#161628"), hexc("#1d1d36")], 9, 14)
    if name == "grass_dark_a": return noise_tile(hexc("#33503a"), [hexc("#2a4430"), hexc("#3d5f45")], 10)
    if name == "grass_dark_b": return noise_tile(hexc("#2f4a36"), [hexc("#264029"), hexc("#3a5a41")], 11, 34)
    if name == "path_dark": return noise_tile(hexc("#5c5666"), [hexc("#4c4756"), hexc("#6b6577")], 12, 34)
    if name == "stone_cracked":
        img = make_tile("stone_floor", 4); d = ImageDraw.Draw(img); d.line([4, 4, 12, 14, 9, 22, 18, 30], fill=hexc("#454a5a"), width=1); return img
    if name == "bush_wall": return noise_tile(hexc("#3a8c40"), [hexc("#2d7433"), hexc("#55b058")], 13, 40)
    if name == "cliff_edge":
        img = Image.new("RGBA", (S, S), hexc("#7a6a58")); d = ImageDraw.Draw(img); d.rectangle([0, 0, 31, 9], fill=G)
        for x in range(0, 32, 6): d.line([x, 10, x + 3, 31], fill=hexc("#5f5142"))
        return img
    if name == "scorched_ground": return noise_tile(hexc("#d9923a"), [hexc("#c27a28"), hexc("#f0b35c")], 14, 36)
    if name == "sun_tile":
        img = Image.new("RGBA", (S, S), hexc("#ffe27a")); d = ImageDraw.Draw(img); d.ellipse([8, 8, 23, 23], fill=SUN, outline=SUN_D); return img
    if name.startswith("grass_edge"):
        img = noise_tile(G, [G2, G3], 15); d = ImageDraw.Draw(img); c = hexc("#c79a63")
        if name.endswith("n"): d.rectangle([0, 0, 31, 5], fill=c)
        if name.endswith("s"): d.rectangle([0, 26, 31, 31], fill=c)
        if name.endswith("e"): d.rectangle([26, 0, 31, 31], fill=c)
        if name.endswith("w"): d.rectangle([0, 0, 5, 31], fill=c)
        return img
    if name == "stairs":
        img = Image.new("RGBA", (S, S), hexc("#9aa1b3")); d = ImageDraw.Draw(img)
        for y in range(0, 32, 8): d.rectangle([0, y, 31, y + 5], fill=hexc("#b9c0cf")); d.line([0, y + 6, 31, y + 6], fill=hexc("#6f7689"))
        return img
    if name == "door_mat":
        img = Image.new("RGBA", (S, S), hexc("#b87c46")); d = ImageDraw.Draw(img); d.rectangle([4, 8, 27, 23], fill=hexc("#7a4b2a"), outline=INK); d.line([8, 15, 23, 15], fill=hexc("#c79a63")); return img
    if name == "rug_blue":
        img = Image.new("RGBA", (S, S), hexc("#3a67c8")); d = ImageDraw.Draw(img); d.rectangle([3, 3, 28, 28], outline=hexc("#9fc2ff")); return img
    if name == "glow_floor":
        img = Image.new("RGBA", (S, S), hexc("#ffeaa0")); d = ImageDraw.Draw(img)
        for (x, y) in ((6, 6), (22, 10), (12, 24), (26, 26)): d.rectangle([x, y, x + 1, y + 1], fill=WHITE)
        return img
    return Image.new("RGBA", (S, S), (255, 0, 255, 255))

def make_tileset():
    cols, rows = 8, 4
    sheet = Image.new("RGBA", (cols * 32, rows * 32), (0, 0, 0, 0))
    for i, n in enumerate(TILE_NAMES): sheet.paste(make_tile(n, i), ((i % cols) * 32, (i // cols) * 32))
    save(sheet, "Tilemaps/rowbanic_tileset_s32x32.png", "32 tiles, 8x4, 32px; index order in tileset_index.json")
    big = sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST)
    save(big, "Tilemaps/_preview_tileset_x3.png", "preview only (do not import)")
    idx = {"tileSize": 32, "columns": cols, "rows": rows, "pixelsPerUnit": 32, "tiles": {n: i for i, n in enumerate(TILE_NAMES)}, "tileList": [{"name": n, "index": i} for i, n in enumerate(TILE_NAMES)],
           "unitySpriteNames": {n: "rowbanic_tileset_%d" % i for i, n in enumerate(TILE_NAMES)}}
    out = os.path.join(GA, "Resources", "Data", "Maps"); os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "tileset_index.json"), "w") as f: json.dump(idx, f, indent=2)

# ---------------- UI KIT ----------------
NAVY = hexc("#141a33"); NAVY2 = hexc("#1f2850"); EDGE = hexc("#0a0d1c")

def panel9(size=96, border=16, fill=NAVY, fill2=NAVY2, gold=True):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, size - 1, size - 1], radius=10, fill=EDGE)
    d.rounded_rectangle([2, 2, size - 3, size - 3], radius=8, fill=GOLD_D if gold else hexc("#3b4670"))
    d.rounded_rectangle([4, 4, size - 5, size - 5], radius=7, fill=GOLD if gold else hexc("#5b6aa0"))
    d.rounded_rectangle([6, 6, size - 7, size - 7], radius=6, fill=fill)
    d.rectangle([8, 8, size - 9, 8 + (size - 16) // 3], fill=fill2)
    d.rounded_rectangle([6, 6, size - 7, size - 7], radius=6, outline=hexc("#0b0f22"))
    return img

def button9(state, w=96, h=96):
    cols = {"normal": (hexc("#2c6fd6"), hexc("#4a92ff"), hexc("#17408a")), "hover": (hexc("#3a82ee"), hexc("#6fb0ff"), hexc("#1d4fa6")),
            "pressed": (hexc("#1d4fa6"), hexc("#2c6fd6"), hexc("#10306b")), "disabled": (hexc("#4a4f60"), hexc("#636a80"), hexc("#2c2f3a"))}[state]
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    off = 3 if state == "pressed" else 0
    d.rounded_rectangle([0, 6, w - 1, h - 1], radius=14, fill=EDGE)
    d.rounded_rectangle([2, 8 - off // 2, w - 3, h - 3 - off], radius=12, fill=cols[2])
    d.rounded_rectangle([2, 4 + off, w - 3, h - 9], radius=12, fill=cols[0], outline=EDGE, width=2)
    d.rounded_rectangle([6, 8 + off, w - 7, h // 2 - 2], radius=8, fill=cols[1])
    if state in ("normal", "hover"):
        d.rounded_rectangle([2, 4, w - 3, h - 9], radius=12, outline=GOLD if state == "hover" else hexc("#10306b"), width=2)
    return img

def make_ui():
    save(panel9(), "Sprites/UI/ui_panel_nine16.png", "9-slice, border 16")
    save(panel9(gold=False), "Sprites/UI/ui_panel_plain_nine16.png", "9-slice, border 16")
    # dialogue box: wide, 9-slice
    dlg = Image.new("RGBA", (192, 96), (0, 0, 0, 0)); p = panel9(96)
    dlg.paste(p.crop((0, 0, 48, 96)), (0, 0)); dlg.paste(p.crop((48, 0, 96, 96)), (144, 0))
    d = ImageDraw.Draw(dlg); mid = p.crop((47, 0, 49, 96)).resize((96, 96), Image.NEAREST); dlg.paste(mid, (48, 0))
    save(dlg, "Sprites/UI/ui_dialogue_box_nine16.png", "dialogue box, 9-slice border 16, anchor bottom-stretch")
    # name plate
    n = panel9(96); n = n.resize((192, 64), Image.NEAREST) if False else Image.new("RGBA", (192, 64), (0, 0, 0, 0))
    nd = ImageDraw.Draw(n); nd.rounded_rectangle([0, 0, 191, 63], radius=12, fill=EDGE); nd.rounded_rectangle([3, 3, 188, 60], radius=10, fill=BLUE_D, outline=GOLD, width=2)
    nd.rounded_rectangle([7, 7, 184, 28], radius=7, fill=BLUE)
    save(n, "Sprites/UI/ui_nameplate_nine16.png", "speaker name plate, 9-slice")
    for st in ("normal", "hover", "pressed", "disabled"):
        save(button9(st), "Sprites/UI/ui_button_%s_nine20.png" % st, "menu button 9-slice border 20")
    # choice button
    for st, c in (("normal", hexc("#232c52")), ("hover", hexc("#34417a"))):
        img = Image.new("RGBA", (96, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        d.rounded_rectangle([0, 0, 95, 63], radius=12, fill=EDGE); d.rounded_rectangle([3, 3, 92, 60], radius=10, fill=c, outline=GOLD if st == "hover" else hexc("#5b6aa0"), width=2)
        save(img, "Sprites/UI/ui_choice_%s_nine16.png" % st, "dialogue choice button 9-slice")
    # objective banner
    img = Image.new("RGBA", (96, 48), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, 95, 47], radius=10, fill=(10, 13, 28, 215), outline=GOLD, width=2)
    save(img, "Sprites/UI/ui_objective_banner_nine14.png", "objective HUD banner 9-slice")
    # slider / toggle
    img = Image.new("RGBA", (64, 16), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.rounded_rectangle([0, 2, 63, 13], radius=6, fill=EDGE, outline=hexc("#5b6aa0")); save(img, "Sprites/UI/ui_slider_bg_nine8.png", "slider background")
    img = Image.new("RGBA", (64, 16), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.rounded_rectangle([0, 2, 63, 13], radius=6, fill=BLUE, outline=INK); save(img, "Sprites/UI/ui_slider_fill_nine8.png", "slider fill")
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.ellipse([2, 2, 29, 29], fill=GOLD, outline=GOLD_D, width=2); d.ellipse([9, 7, 17, 13], fill=hexc("#fff3c0")); save(img, "Sprites/UI/ui_slider_handle.png", "slider handle")
    for on in (False, True):
        img = Image.new("RGBA", (64, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.rounded_rectangle([0, 0, 63, 31], radius=15, fill=hexc("#3ec46d") if on else hexc("#4a4f60"), outline=INK, width=2)
        d.ellipse([34 if on else 4, 4, 58 if on else 28, 28], fill=WHITE, outline=INK, width=2); save(img, "Sprites/UI/ui_toggle_%s.png" % ("on" if on else "off"), "toggle")
    # portrait frame
    img = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, 255, 255], radius=18, fill=EDGE); d.rounded_rectangle([4, 4, 251, 251], radius=15, fill=GOLD); d.rounded_rectangle([9, 9, 246, 246], radius=12, fill=hexc("#10162e"))
    save(img, "Sprites/UI/ui_portrait_frame.png", "portrait frame (portrait goes inside)")
    # next arrow
    sheet = Image.new("RGBA", (64, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(sheet)
    for f in range(2): d.polygon([(8 + f * 32, 8 + f * 3), (24 + f * 32, 8 + f * 3), (16 + f * 32, 22 + f * 3)], fill=GOLD, outline=GOLD_D)
    save(sheet, "Sprites/UI/ui_next_arrow_s32x32.png", "2-frame bobbing 'continue' arrow")
    # chapter title card frame 1600x300
    img = Image.new("RGBA", (1600, 300), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, 1599, 299], radius=28, fill=(8, 10, 24, 225), outline=GOLD, width=6); d.rounded_rectangle([16, 16, 1583, 283], radius=20, outline=GOLD_D, width=2)
    save(img, "Sprites/UI/ui_chapter_card_frame.png", "chapter title card frame (text is runtime TMP)")
    # fade
    save(Image.new("RGBA", (4, 4), (0, 0, 0, 255)), "Sprites/UI/ui_fade_black.png", "1 colour, scale to full screen")
    # about + version plate
    save(icon_circle("i"), "Sprites/UI/ui_about_button.png", "about/info button (menu bottom-right)")
    img = Image.new("RGBA", (192, 48), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.rounded_rectangle([0, 0, 191, 47], radius=10, fill=(10, 13, 28, 200), outline=hexc("#5b6aa0"), width=2)
    save(img, "Sprites/UI/ui_version_plate_nine12.png", "version plate (menu bottom-left)")
    # HUD bars
    for nm, c in (("aura", hexc("#b46bf0")), ("hype", hexc("#ff4fa3"))):
        img = Image.new("RGBA", (128, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(img); d.rounded_rectangle([0, 0, 127, 23], radius=10, fill=EDGE); d.rounded_rectangle([3, 3, 124, 20], radius=8, fill=c)
        save(img, "Sprites/UI/ui_bar_%s_nine10.png" % nm, "HUD bar")

def icon_circle(ch):
    img = Image.new("RGBA", (96, 96), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse([0, 0, 95, 95], fill=EDGE); d.ellipse([4, 4, 91, 91], fill=GOLD); d.ellipse([9, 9, 86, 86], fill=NAVY2)
    d.text((48, 50), ch, font=font("serif", 56), fill=GOLD, anchor="mm"); return img

# ---------------- MOBILE CONTROLS ----------------
def circle_ui(size, ring, fillc, glyph=None, glyph_color=WHITE):
    S = 4; big = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0)); d = ImageDraw.Draw(big)
    d.ellipse([0, 0, size * S - 1, size * S - 1], fill=fillc, outline=ring, width=5 * S)
    if glyph:
        d.text((size * S // 2, size * S // 2 + 4 * S), glyph, font=font("black", int(size * 0.42 * S)), fill=glyph_color, anchor="mm")
    return big.resize((size, size), Image.LANCZOS)

def make_mobile():
    save(circle_ui(256, (255, 255, 255, 190), (20, 26, 51, 120)), "Sprites/MobileControls/mc_stick_base.png", "OnScreenStick background")
    save(circle_ui(112, (255, 255, 255, 230), (74, 146, 255, 220)), "Sprites/MobileControls/mc_stick_knob.png", "OnScreenStick handle")
    for nm, g, c in (("interact", "A", hexc("#3ec46d")), ("skip", "B", hexc("#e0b030")), ("menu", "II", hexc("#4a92ff")), ("run", "R", hexc("#ff4fa3"))):
        save(circle_ui(160, (255, 255, 255, 230), c[:3] + (210,), g), "Sprites/MobileControls/mc_btn_%s.png" % nm, "OnScreenButton")
        save(circle_ui(160, (255, 255, 255, 255), tuple(int(v * 0.7) for v in c[:3]) + (240,), g), "Sprites/MobileControls/mc_btn_%s_pressed.png" % nm, "OnScreenButton pressed")

# ---------------- LOGO ----------------
def make_logo():
    W, H = 1600, 520; img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    # castle crown above R
    cx = W // 2
    for i, x in enumerate((cx - 100, cx - 20, cx + 60)):
        d.rectangle([x, 10, x + 40, 60], fill=BLUE, outline=INK, width=4)
    d.rectangle([cx - 100, 50, cx + 100, 90], fill=BLUE, outline=INK, width=4)
    ft = font("black", 250)
    # shadow layers
    for off in range(14, 0, -2): d.text((cx + off, 220 + off), "ROWBANIC", font=ft, fill=hexc("#0a0d1c"), anchor="mm", stroke_width=14, stroke_fill=hexc("#0a0d1c"))
    d.text((cx, 220), "ROWBANIC", font=ft, fill=GOLD_D, anchor="mm", stroke_width=14, stroke_fill=INK)
    mask = Image.new("L", (W, H), 0); ImageDraw.Draw(mask).text((cx, 220), "ROWBANIC", font=ft, fill=255, anchor="mm")
    grad = Image.new("RGBA", (W, H)); gd = ImageDraw.Draw(grad)
    for y in range(H): gd.line([0, y, W, y], fill=lerp(hexc("#fff3b0"), hexc("#e09a1f"), min(1, max(0, (y - 100) / 240))))
    img.paste(grad, (0, 0), mask)
    d.text((cx, 410), "THE DEPRESSION ARC", font=font("anton", 112), fill=hexc("#8fd0ff"), anchor="mm", stroke_width=10, stroke_fill=INK)
    save(img, "Sprites/UI/ui_logo_title.png", "main-menu logo, transparent")
    small = img.resize((800, 260), Image.LANCZOS); save(small, "Sprites/UI/ui_logo_title_small.png", "mobile logo")

def make_all():
    make_tileset(); make_ui(); make_mobile(); make_logo()

if __name__ == "__main__": make_all()
