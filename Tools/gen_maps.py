"""ASCII tilemap layouts -> Resources/Data/Maps/<chapter>_map.json (read by RowbanicSceneBuilder)."""
import json, os, random, math
from rb_common import GA

LEGEND = {".": "grass_a", ",": "grass_b", "f": "grass_flowers", "p": "dirt_path", "S": "stone_floor", "W": "wood_floor", "~": "water_a",
          "#": "wall_top", "B": "wall_brick", "H": "hedge", "s": "sand", "c": "cafe_checker_a", "d": "cafe_checker_b", "R": "carpet_red",
          "V": "void_dark", "g": "grass_dark_a", "G": "grass_dark_b", "q": "path_dark", "k": "stone_cracked", "o": "scorched_ground",
          "u": "sun_tile", "m": "door_mat", "r": "rug_blue", "L": "glow_floor", "C": "cliff_edge", "T": "bush_wall"}
SOLID = ["#", "B", "H", "~", "V", "T", "C"]

class Grid:
    def __init__(s, w, h, fill="."): s.w, s.h = w, h; s.g = [[fill] * w for _ in range(h)]  # g[y_from_bottom][x]
    def set(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h: s.g[y][x] = c
    def rect(s, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.set(x, y, c)
    def frame(s, x0, y0, x1, y1, c):
        for x in range(x0, x1 + 1): s.set(x, y0, c); s.set(x, y1, c)
        for y in range(y0, y1 + 1): s.set(x0, y, c); s.set(x1, y, c)
    def disc(s, cx, cy, r, c):
        for y in range(s.h):
            for x in range(s.w):
                if (x + .5 - cx) ** 2 + (y + .5 - cy) ** 2 <= r * r: s.set(x, y, c)
    def scatter(s, base, c, chance, seed):
        rnd = random.Random(seed)
        for y in range(s.h):
            for x in range(s.w):
                if s.g[y][x] == base and rnd.random() < chance: s.g[y][x] = c
    def rows(s): return ["".join(r) for r in reversed(s.g)]  # top row first

def write(cid, grid, decor, spawn, music=""):
    out = os.path.join(GA, "Resources", "Data", "Maps"); os.makedirs(out, exist_ok=True)
    data = {"id": cid, "width": grid.w, "height": grid.h, "tileSize": 32, "pixelsPerUnit": 32, "legend": [{"c": k, "tile": v} for k, v in LEGEND.items()], "solidChars": SOLID,
            "rowsTopToBottom": grid.rows(), "decor": [{"sprite": a, "x": b, "y": c, "solid": s} for (a, b, c, s) in decor], "playerSpawn": {"x": spawn[0], "y": spawn[1]}}
    with open(os.path.join(out, "%s_map.json" % cid), "w") as f: json.dump(data, f, indent=1)

def ch00():
    g = Grid(32, 20, "W"); g.frame(0, 0, 31, 19, "#"); g.rect(0, 17, 31, 19, "#"); g.rect(12, 7, 20, 12, "r"); g.rect(14, 1, 17, 1, "m")
    for x in range(0, 32): g.set(x, 16, "B")
    decor = [("prop_bench", 5.0, 5.0, True), ("prop_cafe_table", 24.5, 6.0, True), ("prop_lamp", 3.0, 14.0, False)]
    write("ch00_prologue", g, decor, (16.5, 3.5))

def ch01():
    g = Grid(48, 28, "."); g.scatter(".", ",", .25, 1); g.scatter(".", "f", .05, 2); g.scatter(",", "f", .04, 3)
    g.frame(0, 0, 47, 27, "H")
    g.rect(1, 12, 46, 14, "p"); g.rect(17, 8, 29, 18, "S"); g.rect(38, 14, 39, 17, "p")
    g.rect(33, 17, 45, 26, "B"); g.rect(34, 18, 44, 25, "c")
    for y in range(18, 26):
        for x in range(34, 45):
            if (x + y) % 2: g.set(x, y, "d")
    g.rect(38, 17, 39, 17, "m"); g.rect(34, 24, 44, 24, "R")
    g.rect(4, 3, 10, 8, "~"); g.frame(3, 2, 11, 9, "s"); g.rect(4, 3, 10, 8, "~")
    decor = [("prop_tree", 3.0, 24.0, True), ("prop_tree", 8.0, 25.0, True), ("prop_tree", 14.0, 24.0, True), ("prop_tree", 28.0, 25.0, True),
             ("prop_house", 10.0, 22.0, True), ("prop_house", 20.0, 24.0, True), ("prop_bench", 20.0, 10.0, False), ("prop_bench", 26.0, 16.0, False),
             ("prop_lamp", 17.0, 18.0, False), ("prop_lamp", 29.0, 8.0, False), ("prop_sign", 6.0, 15.5, False), ("prop_bush", 14.0, 5.0, True),
             ("prop_cafe_table", 36.0, 22.0, True), ("prop_cafe_table", 41.0, 21.0, True), ("prop_flowers", 24.0, 5.0, False), ("prop_rock", 30.0, 3.0, True)]
    write("ch01_girlfriend_quest", g, decor, (3.5, 13.0))

def ch02():
    g = Grid(48, 28, "f"); g.scatter("f", ".", .5, 4); g.scatter(".", ",", .2, 5); g.frame(0, 0, 47, 27, "H")
    g.rect(1, 13, 20, 15, "p"); g.disc(24, 14, 8, "o"); g.disc(24, 14, 5, "s"); g.disc(24, 14, 2, "u"); g.rect(28, 13, 46, 15, "p")
    g.rect(38, 3, 44, 7, "~")
    decor = [("prop_tree", 4.0, 24.0, True), ("prop_tree", 12.0, 25.0, True), ("prop_tree", 36.0, 25.0, True), ("prop_tree", 44.0, 23.0, True),
             ("prop_rock", 14.0, 8.0, True), ("prop_bush", 16.0, 20.0, True), ("prop_flowers", 8.0, 9.0, False), ("prop_sign", 4.0, 12.0, False), ("prop_bench", 31.0, 10.0, False)]
    write("ch02_sun_hostage", g, decor, (3.5, 14.0))

def ch03():
    g = Grid(40, 24, "V"); g.disc(20, 12, 10, "k"); g.disc(20, 12, 7, "S"); g.disc(20, 12, 2.5, "q"); g.rect(2, 11, 12, 13, "q"); g.rect(28, 11, 38, 13, "q")
    decor = [("prop_rock", 12.0, 6.0, True), ("prop_rock", 28.0, 18.0, True)]
    write("ch03_confrontation", g, decor, (3.5, 12.0))

def ch04():
    g = Grid(56, 24, "g"); g.scatter("g", "G", .35, 6); g.frame(0, 0, 55, 23, "V")
    g.rect(1, 11, 54, 13, "q")
    g.rect(6, 6, 16, 17, "c")  # cafe memory
    for y in range(6, 18):
        for x in range(6, 17):
            if (x + y) % 2: g.set(x, y, "d")
    g.frame(5, 5, 17, 18, "B"); g.rect(10, 5, 12, 5, "m"); g.rect(5, 11, 5, 13, "m"); g.rect(17, 11, 17, 13, "m")
    g.disc(30, 12, 6, "o"); g.disc(30, 12, 3, "s")
    g.rect(40, 9, 52, 15, "C"); g.rect(40, 10, 52, 14, "L")
    decor = [("prop_tree", 22.0, 20.0, True), ("prop_tree", 24.0, 5.0, True), ("prop_raincloud", 8.0, 21.0, False), ("prop_cafe_table", 9.0, 9.0, True), ("prop_cafe_table", 14.0, 15.0, True),
             ("prop_rock", 36.0, 17.0, True), ("prop_flowers", 34.0, 8.0, False), ("prop_lamp", 39.0, 14.5, False)]
    write("ch04_depression_finale", g, decor, (2.5, 12.0))

def previews():
    from PIL import Image
    from rb_common import ART, save
    t = Image.open(os.path.join(ART, "Tilemaps", "rowbanic_tileset_s32x32.png"))
    idx = json.load(open(os.path.join(GA, "Resources/Data/Maps/tileset_index.json")))["tiles"]
    tile = lambda n: (lambda i: t.crop(((i % 8) * 32, (i // 8) * 32, (i % 8) * 32 + 32, (i // 8) * 32 + 32)))(idx[n])
    for cid in ["ch00_prologue", "ch01_girlfriend_quest", "ch02_sun_hostage", "ch03_confrontation", "ch04_depression_finale"]:
        m = json.load(open(os.path.join(GA, "Resources/Data/Maps/%s_map.json" % cid))); leg = {e["c"]: e["tile"] for e in m["legend"]}
        img = Image.new("RGBA", (m["width"] * 32, m["height"] * 32))
        for r, row in enumerate(m["rowsTopToBottom"]):
            for x, c in enumerate(row): img.paste(tile(leg[c]), (x * 32, r * 32))
        for dcr in m["decor"]:
            p = Image.open(os.path.join(ART, "Sprites/Props/%s.png" % dcr["sprite"])).convert("RGBA")
            img.alpha_composite(p, (int(dcr["x"] * 32 - p.width / 2), int((m["height"] - dcr["y"]) * 32 - p.height)))
        save(img.resize((img.width // 2, img.height // 2)), "Tilemaps/_preview_%s.png" % cid, "preview render of layout (reference only; do not import)")

if __name__ == "__main__":
    ch00(); ch01(); ch02(); ch03(); ch04(); previews(); print("maps ok")
