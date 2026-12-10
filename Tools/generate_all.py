"""Regenerates the whole asset pack from scratch.  python3 generate_all.py   (needs Pillow; fonts are baked into the images only)"""
import os, csv, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rb_common
for sub in ("Sprites", "Backgrounds", "Skyboxes", "Tilemaps"):
    shutil.rmtree(os.path.join(rb_common.ART, sub), ignore_errors=True)
import gen_sprites, gen_tiles_ui, gen_portraits, gen_scenes, gen_maps, build_chapters
gen_sprites.make_all(); gen_tiles_ui.make_all(); gen_portraits.make_all(); gen_scenes.make_all()
gen_maps.ch00(); gen_maps.ch01(); gen_maps.ch02(); gen_maps.ch03(); gen_maps.ch04(); gen_maps.previews()
import subprocess; subprocess.check_call([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_chapters.py")])
docs = os.path.join(rb_common.PACK, "Docs"); os.makedirs(docs, exist_ok=True)
with open(os.path.join(docs, "asset_manifest.csv"), "w", newline="") as f:
    w = csv.writer(f); w.writerow(["path_under_GameAssets", "type", "size", "note"])
    for row in sorted(set(rb_common.MANIFEST)): w.writerow(row)
print("done:", len(set(rb_common.MANIFEST)), "image assets")
