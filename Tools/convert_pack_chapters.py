"""Converts Rowbanic Asset Pack v1 chapter JSONs (Tools/pack_source/Chapters/) into
dual-compatible chapter JSONs (Resources/Data/Chapters/) and DialogueRunner sequences
(Resources/Data/Dialogue/pack_<chapterId>.json), validating all references and assets.

Run from repository root:
    python Tools/convert_pack_chapters.py
"""
import json
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
PACK_CHAPTERS_DIR = os.path.join(ROOT, "Tools", "pack_source", "Chapters")
OUT_CHAPTERS_DIR = os.path.join(ROOT, "Assets", "Rowbanic", "GameAssets", "Resources", "Data", "Chapters")
OUT_DIALOGUE_DIR = os.path.join(ROOT, "Assets", "Rowbanic", "GameAssets", "Resources", "Data", "Dialogue")
GAME_ASSETS_DIR = os.path.join(ROOT, "Assets", "Rowbanic", "GameAssets")
PORTRAITS_DIR = os.path.join(GAME_ASSETS_DIR, "Art", "Sprites", "Portraits")
ITEMS_DIR = os.path.join(GAME_ASSETS_DIR, "Art", "Sprites", "Items")

CHAPTER_META = {
    "ch00_prologue": {
        "requiredFlagToUnlock": "",
        "completionFlag": "ch00_complete",
    },
    "ch01_girlfriend_quest": {
        "requiredFlagToUnlock": "",
        "completionFlag": "ch01_complete",
    },
    "ch02_sun_hostage": {
        "requiredFlagToUnlock": "ch01_complete",
        "completionFlag": "ch02_complete",
    },
    "ch03_confrontation": {
        "requiredFlagToUnlock": "ch02_complete",
        "completionFlag": "ch03_complete",
    },
    "ch04_depression_finale": {
        "requiredFlagToUnlock": "ch03_complete",
        "completionFlag": "finale_done",
    },
}


def validate_chapter(data):
    cid = data.get("chapterId", "")
    nodes = data.get("nodes", [])
    node_ids = {n["id"] for n in nodes}
    errors = []

    if data.get("startNode"):
        if data["startNode"] not in node_ids:
            errors.append(f"startNode '{data['startNode']}' not found in nodes")

    flags_declared = set(data.get("flagsDefault", {}).keys())
    flags_used = set()

    for n in nodes:
        nid = n["id"]
        if n.get("next") and n["next"] not in node_ids:
            errors.append(f"node '{nid}' next '{n['next']}' not found")

        for c in n.get("choices", []):
            if c.get("next") not in node_ids:
                errors.append(f"node '{nid}' choice next '{c.get('next')}' not found")
            flags_used |= set(c.get("setFlags", [])) | set(c.get("requireFlags", [])) | set(c.get("hideIfFlags", []))

        for b in n.get("branches", []):
            if b.get("next") not in node_ids:
                errors.append(f"node '{nid}' branch next '{b.get('next')}' not found")
            flags_used |= set(b.get("requireFlags", [])) | set(b.get("hideIfFlags", []))

        portrait = n.get("portrait", "")
        if portrait:
            p_file = os.path.join(PORTRAITS_DIR, portrait + ".png")
            if not os.path.exists(p_file):
                errors.append(f"node '{nid}' missing portrait '{p_file}'")

        oe = n.get("onEnter", {})
        flags_used |= set(oe.get("setFlags", [])) | set(oe.get("clearFlags", []))
        if oe.get("giveItem"):
            i_file = os.path.join(ITEMS_DIR, oe["giveItem"] + ".png")
            if not os.path.exists(i_file):
                errors.append(f"node '{nid}' missing item '{i_file}'")
        if oe.get("background"):
            b_file = os.path.join(GAME_ASSETS_DIR, oe["background"] + ".jpg")
            if not os.path.exists(b_file):
                errors.append(f"node '{nid}' missing background '{b_file}'")

    scene = data.get("scene", {})
    for npc in scene.get("npcs", []):
        if npc.get("startNode") not in node_ids:
            errors.append(f"npc '{npc.get('id')}' startNode '{npc.get('startNode')}' not found")
        for alt in npc.get("altStarts", []):
            if alt.get("startNode") not in node_ids:
                errors.append(f"npc '{npc.get('id')}' altStart '{alt.get('startNode')}' not found")
            flags_used |= set(alt.get("requireFlags", []))
        flags_used |= set(npc.get("requireFlags", [])) | set(npc.get("hideIfFlags", []))

    for zone in scene.get("triggerZones", []):
        if zone.get("startNode") not in node_ids:
            errors.append(f"zone '{zone.get('id')}' startNode '{zone.get('startNode')}' not found")
        flags_used |= (
            set(zone.get("requireFlags", []))
            | set(zone.get("hideIfFlags", []))
            | set(zone.get("onEnterSetFlags", []))
        )

    ex = scene.get("exit", {})
    if ex:
        flags_used |= set(ex.get("requireFlags", []))

    undeclared = sorted(flags_used - flags_declared)
    if undeclared:
        errors.append(f"undeclared flags: {undeclared}")

    if errors:
        raise ValueError(f"[{cid}] validation failed:\n  - " + "\n  - ".join(errors))


def to_stat_list(stat_dict):
    return [{"key": k, "value": int(v)} for k, v in (stat_dict or {}).items()]


def convert_chapter(raw):
    cid = raw["chapterId"]
    meta = CHAPTER_META.get(cid, {"requiredFlagToUnlock": "", "completionFlag": ""})

    # Build StoryDirector-compatible objectives while preserving id/text fields
    converted_objectives = []
    for obj in raw.get("objectives", []):
        converted_objectives.append({
            "objectiveId": obj.get("id", obj.get("objectiveId", "")),
            "title": obj.get("text", obj.get("title", "")),
            "description": obj.get("text", obj.get("description", "")),
            "completionFlag": "",
            "isOptional": False,
            "id": obj.get("id", ""),
            "text": obj.get("text", ""),
        })

    # Convert ChapterDef preserving both Unity StoryChapterData & PackTools v1 keys
    out_chapter = dict(raw)
    out_chapter["chapterNumber"] = int(raw.get("order", 0))
    out_chapter["description"] = raw.get("subtitle", "")
    out_chapter["openingDialogueId"] = ""
    out_chapter["completionDialogueId"] = ""
    out_chapter["bgmKey"] = raw.get("music", "")
    out_chapter["thumbnailResourceKey"] = raw.get("thumbnail", "")
    out_chapter["requiredFlagToUnlock"] = meta["requiredFlagToUnlock"]
    out_chapter["completionFlag"] = meta["completionFlag"]
    out_chapter["objectives"] = converted_objectives
    out_chapter["flagDefaultsList"] = [
        {"key": k, "value": bool(v)} for k, v in raw.get("flagsDefault", {}).items()
    ]
    out_chapter["statDefaultsList"] = to_stat_list(raw.get("stats", {}))

    # Build DialogueRunner-compatible DialogueSequenceData
    lines = []
    for n in raw.get("nodes", []):
        oe = n.get("onEnter", {})
        portrait = n.get("portrait", "")
        portrait_key = f"Art/Sprites/Portraits/{portrait}" if portrait else ""

        choices = []
        for c in n.get("choices", []):
            set_flags = list(c.get("setFlags", []))
            choices.append({
                "choiceText": c.get("text", ""),
                "nextLineId": c.get("next", ""),
                "nextSequenceId": "",
                "requiredFlag": c["requireFlags"][0] if len(c.get("requireFlags", [])) == 1 else "",
                "setFlagOnSelect": set_flags[0] if len(set_flags) == 1 else "",
                "completeObjectiveId": "",
                "requireFlags": list(c.get("requireFlags", [])),
                "hideIfFlags": list(c.get("hideIfFlags", [])),
                "setFlags": set_flags,
                "stats": to_stat_list(c.get("stats", {})),
            })

        branches = []
        for b in n.get("branches", []):
            branches.append({
                "nextLineId": b.get("next", ""),
                "requireFlags": list(b.get("requireFlags", [])),
                "hideIfFlags": list(b.get("hideIfFlags", [])),
                "minStats": to_stat_list(b.get("minStats", {})),
            })

        next_id = n.get("next", "")
        if not next_id and not choices and not branches:
            next_id = "__END__"

        set_on_enter = list(oe.get("setFlags", []))
        lines.append({
            "lineId": n["id"],
            "speakerId": (n.get("speaker", "") or "").lower().replace(" ", "_"),
            "speakerName": n.get("speaker", ""),
            "portraitResourceKey": portrait_key,
            "text": n.get("text", ""),
            "voiceCueKey": "Audio/SFX/sfx_dialogue_blip_placeholder",
            "setFlagOnDisplay": set_on_enter[0] if len(set_on_enter) == 1 else "",
            "nextLineId": next_id,
            "choices": choices,
            "branches": branches,
            "setFlagsOnDisplay": set_on_enter,
            "clearFlagsOnDisplay": list(oe.get("clearFlags", [])),
            "statsOnDisplay": to_stat_list(oe.get("stats", {})),
            "objectiveAdd": oe.get("objectiveAdd", ""),
            "objectiveComplete": oe.get("objectiveComplete", ""),
            "giveItem": oe.get("giveItem", ""),
            "fx": oe.get("fx", ""),
            "music": oe.get("music", ""),
            "background": oe.get("background", ""),
        })

    dialogue_seq = {
        "sequenceId": f"pack_{cid}",
        "title": raw.get("title", cid),
        "lines": lines,
    }
    return out_chapter, dialogue_seq


def main():
    os.makedirs(OUT_CHAPTERS_DIR, exist_ok=True)
    os.makedirs(OUT_DIALOGUE_DIR, exist_ok=True)

    source_files = sorted(
        f for f in os.listdir(PACK_CHAPTERS_DIR) if f.endswith(".json")
    )
    if not source_files:
        print("No source chapter files found in", PACK_CHAPTERS_DIR, file=sys.stderr)
        return 1

    for fname in source_files:
        src_path = os.path.join(PACK_CHAPTERS_DIR, fname)
        with open(src_path, "r", encoding="utf-8") as f:
            raw = json.load(f)

        validate_chapter(raw)
        out_chapter, dialogue_seq = convert_chapter(raw)

        chap_out_path = os.path.join(OUT_CHAPTERS_DIR, fname)
        with open(chap_out_path, "w", encoding="utf-8") as f:
            json.dump(out_chapter, f, indent=2, ensure_ascii=False)

        if dialogue_seq["lines"]:
            dlg_out_path = os.path.join(OUT_DIALOGUE_DIR, f"pack_{raw['chapterId']}.json")
            with open(dlg_out_path, "w", encoding="utf-8") as f:
                json.dump(dialogue_seq, f, indent=2, ensure_ascii=False)

        print(f"Converted & validated {fname}: {len(dialogue_seq['lines'])} dialogue nodes")

    return 0


if __name__ == "__main__":
    sys.exit(main())
