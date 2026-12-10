"""Builds the chapter JSON files. Run:  python3 build_chapters.py
Original dialogue only - no transcript lines are copied from any video."""
import json, os, sys
from rb_common import GA

OUT = os.path.join(GA, "Resources", "Data", "Chapters")
os.makedirs(OUT, exist_ok=True)

ROW, ROB, MINA, NOOB, SUN, SEEK, CHAT, BAR = "Rowbanic", "Rob", "Mina", "Slap Noob", "Sol the Sun", "Seek", "Chat", "Barista"

CHARACTERS = [
    dict(id="rowbanic", displayName="Rowbanic", portraitPrefix="rowbanic_", spriteSheet="rowbanic_walk", voice="hyper, self-roasting, narrates to 'chat', confidence that collapses mid-sentence"),
    dict(id="rowbanic_suit", displayName="Rowbanic", portraitPrefix="rowbanic_suit", spriteSheet="rowbanic_suit_walk", voice="same as Rowbanic but trying very hard to sound formal"),
    dict(id="rob", displayName="Rob", portraitPrefix="rob_", spriteSheet="rob_walk", voice="deadpan wingman, short sentences, secretly the heart of the squad"),
    dict(id="mina", displayName="Mina", portraitPrefix="mina_", spriteSheet="mina_walk", voice="warm, polite, a little glitchy; honest when it counts"),
    dict(id="slap_noob", displayName="Slap Noob", portraitPrefix="slap_noob_", spriteSheet="slap_noob_walk", voice="loud shopkeeper energy, sells violence as a feature"),
    dict(id="barista", displayName="Barista", portraitPrefix="", spriteSheet="barista_walk", voice="bone-dry one-liners"),
    dict(id="the_sun", displayName="Sol the Sun", portraitPrefix="sun_", spriteSheet="the_sun_idle", voice="royal 'we', tyrant on the outside, lonely on the inside"),
    dict(id="seek", displayName="Seek", portraitPrefix="seek_", spriteSheet="seek_idle", voice="whispers; mostly eye noises"),
    dict(id="chat_blue", displayName="Chat", portraitPrefix="chat_", spriteSheet="chat_blue_walk", voice="hype crowd, one-line reactions"),
    dict(id="chat_pink", displayName="Chat", portraitPrefix="chat_", spriteSheet="chat_pink_walk", voice="hype crowd, one-line reactions"),
    dict(id="chat_green", displayName="Chat", portraitPrefix="chat_", spriteSheet="chat_green_walk", voice="hype crowd, one-line reactions"),
]

def node(id, who, portrait, text, next=None, choices=None, on=None, branches=None, end=False):
    n = {"id": id, "speaker": who, "portrait": portrait, "text": text}
    if choices: n["choices"] = choices
    elif branches: n["branches"] = branches
    if next: n["next"] = next
    if on: n["onEnter"] = on
    if end or (not next and not choices and not branches): n["end"] = True
    return n

def ch(text, next, setFlags=None, requireFlags=None, hideIfFlags=None, stats=None):
    c = {"text": text, "next": next}
    if setFlags: c["setFlags"] = setFlags
    if requireFlags: c["requireFlags"] = requireFlags
    if hideIfFlags: c["hideIfFlags"] = hideIfFlags
    if stats: c["stats"] = stats
    return c

def br(next, requireFlags=None, hideIfFlags=None, minStats=None):
    b = {"next": next}
    if requireFlags: b["requireFlags"] = requireFlags
    if hideIfFlags: b["hideIfFlags"] = hideIfFlags
    if minStats: b["minStats"] = minStats
    return b

def on(setFlags=None, clearFlags=None, stats=None, objectiveAdd=None, objectiveComplete=None, giveItem=None, fx=None, music=None, background=None):
    o = {}
    for k, v in (("setFlags", setFlags), ("clearFlags", clearFlags), ("stats", stats), ("objectiveAdd", objectiveAdd), ("objectiveComplete", objectiveComplete),
                 ("giveItem", giveItem), ("fx", fx), ("music", music), ("background", background)):
        if v: o[k] = v
    return o

def chapter(cid, title, subtitle, order, scene_name, nxt, start, objectives, flags, stats, scene, nodes, bg, thumb, music="", note=None):
    d = {"schemaVersion": 1, "chapterId": cid, "title": title, "subtitle": subtitle, "order": order, "sceneName": scene_name,
         "map": "Data/Maps/%s_map" % cid, "background": bg, "thumbnail": thumb, "music": music, "nextChapterId": nxt, "startNode": start,
         "stats": stats, "flagsDefault": {f: False for f in flags}, "objectives": objectives, "characters": CHARACTERS, "scene": scene, "nodes": nodes}
    if note: d["_note"] = note
    return d

def validate(data):
    ids = {n["id"] for n in data["nodes"]}; bad = []
    refs = lambda n: ([n["next"]] if n.get("next") else []) + [c["next"] for c in n.get("choices", [])] + [b["next"] for b in n.get("branches", [])]
    for n in data["nodes"]:
        for r in refs(n):
            if r not in ids: bad.append((n["id"], r))
    scene = data["scene"]
    for npc in scene["npcs"]:
        for s in [npc["startNode"]] + [a["startNode"] for a in npc.get("altStarts", [])]:
            if s not in ids: bad.append(("npc:" + npc["id"], s))
    for z in scene["triggerZones"]:
        if z["startNode"] not in ids: bad.append(("zone:" + z["id"], z["startNode"]))
    if data["nodes"] and data["startNode"] not in ids: bad.append(("startNode", data["startNode"]))
    from rb_common import ART
    for n in data["nodes"]:
        if n["portrait"] and not os.path.exists(os.path.join(ART, "Sprites", "Portraits", n["portrait"] + ".png")): bad.append((n["id"], "portrait " + n["portrait"]))
    flagsUsed = set()
    for n in data["nodes"]:
        for c in n.get("choices", []): flagsUsed |= set(c.get("setFlags", [])) | set(c.get("requireFlags", [])) | set(c.get("hideIfFlags", []))
        for b in n.get("branches", []): flagsUsed |= set(b.get("requireFlags", [])) | set(b.get("hideIfFlags", []))
        flagsUsed |= set(n.get("onEnter", {}).get("setFlags", []))
    undeclared = flagsUsed - set(data["flagsDefault"])
    return bad, undeclared

def write(name, data):
    bad, undeclared = validate(data)
    if bad or undeclared: print("!! %s: broken refs=%s undeclared flags=%s" % (name, bad, sorted(undeclared))); sys.exit(1)
    with open(os.path.join(OUT, name + ".json"), "w", encoding="utf-8") as f: json.dump(data, f, indent=2, ensure_ascii=False)
    print("wrote", name, len(data["nodes"]), "nodes")

# =====================================================================================
# CH01 - GIRLFRIEND QUEST
# =====================================================================================
def ch01():
    N = []; a = N.append
    a(node("n1_irl", "Rowbanic (IRL)", "rowbanic_irl", "Quick facecam check-in. Chat, this is the part where I look confident and the camera lies for me.", "n1_intro", on=on(music="theme_town_day")))
    a(node("n1_intro", ROW, "rowbanic_neutral", "Chat, listen. I'm about to do something unhinged.", "n1_intro2"))
    a(node("n1_intro2", ROW, "rowbanic_smug", "Today I get a girlfriend. Not eventually. TODAY. I have a plan. It's mostly vibes.", "n1_plan",
           on=on(objectiveAdd="obj_gf", stats={"aura": 5})))
    a(node("n1_plan", ROW, "rowbanic_neutral", "Step one is...", choices=[
        ch("Look expensive.", "n1_hint_style", setFlags=["plan_style"]),
        ch("Find my wingman.", "n1_hint_wingman", setFlags=["plan_wingman"]),
        ch("Panic, but quietly.", "n1_hint_panic", stats={"cringe": 1})]))
    a(node("n1_hint_style", ROW, "rowbanic_smug", "First impressions are 70 percent fabric. I made that number up and I stand by it.", "n1_plan_end"))
    a(node("n1_hint_wingman", ROW, "rowbanic_neutral", "Every hero needs a sidekick who judges them silently. Rob's perfect for that.", "n1_plan_end"))
    a(node("n1_hint_panic", ROW, "rowbanic_panic", "Great. I'm already sweating through the opening cutscene.", "n1_plan_end"))
    a(node("n1_plan_end", ROW, "rowbanic_neutral", "Town square, then the cafe, then destiny. Let's cook.", on=on(objectiveAdd="obj_find_rob")))

    # Rob
    a(node("n1_rob_1", ROB, "rob_neutral", "Bro, you're doing the face again.", "n1_rob_2"))
    a(node("n1_rob_2", ROW, "rowbanic_neutral", "What face?", "n1_rob_3"))
    a(node("n1_rob_3", ROB, "rob_neutral", "The 'I read one dating tip and now I'm a scientist' face.", "n1_rob_4"))
    a(node("n1_rob_4", ROW, "rowbanic_smug", "Fair. Help me anyway.", "n1_rob_5"))
    a(node("n1_rob_5", ROB, "rob_hype", "Fine. I'm your wingman. Rules: don't lie, don't quote memes at her, and do NOT say 'chat' out loud in the cafe.", "n1_rob_6"))
    a(node("n1_rob_6", ROW, "rowbanic_confused", "That third one is a LOT to ask.", "n1_rob_choice"))
    a(node("n1_rob_choice", ROB, "rob_neutral", "So. How are we doing this?", choices=[
        ch("Smooth guy mode.", "n1_rob_smooth", setFlags=["mode_smooth"]),
        ch("Just be myself.", "n1_rob_honest", setFlags=["mode_honest"], stats={"aura": 10}),
        ch("Say hi and sprint away.", "n1_rob_run", setFlags=["mode_run"], stats={"cringe": 1})]))
    a(node("n1_rob_smooth", ROB, "rob_worried", "Ambitious. I'll stand nearby holding your dignity.", "n1_rob_end"))
    a(node("n1_rob_honest", ROB, "rob_hype", "Wild strategy. It might actually work.", "n1_rob_end"))
    a(node("n1_rob_run", ROB, "rob_neutral", "Honestly? Respect for knowing your limits.", "n1_rob_end"))
    a(node("n1_rob_end", ROB, "rob_neutral", "Go get a tie from the guy in the square. Looking sharp is half the battle. The other half is not tripping.",
           on=on(setFlags=["met_rob"], objectiveComplete="obj_find_rob", objectiveAdd="obj_get_tie")))
    a(node("n1_rob_repeat", ROB, "rob_neutral", "Tie. Square. Go. I believe in you. Mostly."))

    # Slap Noob
    a(node("n1_noob_1", NOOB, "slap_noob_neutral", "OOF! A customer! Want a glove, a tie, or a dangerous amount of confidence?", "n1_noob_2"))
    a(node("n1_noob_2", ROW, "rowbanic_neutral", "Tie. Please. Big day.", "n1_noob_3"))
    a(node("n1_noob_3", NOOB, "slap_noob_neutral", "The tie costs one demo. You stand there, I hit you with the G-X glove, you tell me how it feels.", "n1_noob_4"))
    a(node("n1_noob_4", ROW, "rowbanic_confused", "Why does the price include violence?", "n1_noob_choice"))
    a(node("n1_noob_choice", NOOB, "slap_noob_neutral", "It's a premium service. So?", choices=[
        ch("Deal.", "n1_noob_deal"),
        ch("Let me negotiate.", "n1_noob_neg"),
        ch("Absolutely not.", "n1_noob_no")]))
    a(node("n1_noob_neg", ROW, "rowbanic_smug", "What if I leave you a five-star review?", "n1_noob_neg2"))
    a(node("n1_noob_neg2", NOOB, "slap_noob_neutral", "Reviews can't be worn. ...Fine. My ego is hungry. One slap.", "n1_noob_deal", on=on(setFlags=["noob_negotiated"], stats={"aura": 5})))
    a(node("n1_noob_no", NOOB, "slap_noob_neutral", "Cool. Come back when you're braver. Or when you need a tie. Same thing.", on=on()))
    a(node("n1_noob_deal", NOOB, "slap_noob_neutral", "WHAP! That's the G-X. It does... a thing. Mostly it relocates people.", "n1_noob_deal2", on=on(fx="screenshake")))
    a(node("n1_noob_deal2", ROW, "rowbanic_shocked", "I'm in a different zip code.", "n1_noob_deal3"))
    a(node("n1_noob_deal3", NOOB, "slap_noob_neutral", "Tie's yours. It's red. It says 'trust me' without saying it.", "n1_noob_deal4",
           on=on(giveItem="item_red_tie", setFlags=["got_tie"], objectiveComplete="obj_get_tie", objectiveAdd="obj_cafe")))
    a(node("n1_noob_deal4", NOOB, "slap_noob_neutral", "Cafe's east. A girl named Mina has the corner table. Be normal. Or don't. I'm not your dad."))
    a(node("n1_noob_repeat", NOOB, "slap_noob_neutral", "That tie looks great on you. The slap was a bonus."))

    # Chat crowd
    a(node("n1_chat_blue", CHAT, "chat_neutral", "Bro is wearing a TIE. We're so back."))
    a(node("n1_chat_pink", CHAT, "chat_neutral", "Place your bets. Fumble or W?"))

    # Cafe door zones
    a(node("n1_door_ok", ROW, "rowbanic_suit", "Cafe. Girl. Coffee. This is a documentary now.", "n1_door_ok2",
           on=on(objectiveComplete="obj_cafe", objectiveAdd="obj_talk_mina")))
    a(node("n1_door_ok2", ROW, "rowbanic_panic", "If I fumble, tell chat I was cool in my head.", "n1_door_ok3"))
    a(node("n1_door_ok3", ROW, "rowbanic_neutral", "Breathe. Be normal. ...What is normal?"))
    a(node("n1_door_blocked", ROW, "rowbanic_neutral", "I can't go in looking like I just woke up. I need a tie first."))

    # Barista
    a(node("n1_bar_1", BAR, "", "Welcome. Menu's on the wall. Please don't ask me for relationship advice, I get that a lot.", "n1_bar_2"))
    a(node("n1_bar_2", ROW, "rowbanic_shocked", "I would NEVER.", "n1_bar_3"))
    a(node("n1_bar_3", BAR, "", "You're wearing the tie of a man who would.", "n1_bar_choice"))
    a(node("n1_bar_choice", BAR, "", "So. Coffee, or questions?", choices=[
        ch("One coffee, please.", "n1_bar_coffee", hideIfFlags=["has_coffee"]),
        ch("Where's Mina?", "n1_bar_mina"),
        ch("Nothing, thanks.", "n1_bar_end")]))
    a(node("n1_bar_coffee", BAR, "", "One coffee. Emotional damage is included at no extra charge.", "n1_bar_end", on=on(giveItem="item_coffee", setFlags=["has_coffee"])))
    a(node("n1_bar_mina", BAR, "", "Corner table. Always there. Glows a little. Be normal.", "n1_bar_end"))
    a(node("n1_bar_end", BAR, "", "Next."))

    # Mina
    a(node("n1_mina_1", MINA, "mina_happy", "Oh! Hi! You look like someone who rehearsed this.", "n1_mina_2"))
    a(node("n1_mina_2", ROW, "rowbanic_panic", "No. Yes. Slightly. Hi.", "n1_mina_choice"))
    a(node("n1_mina_choice", MINA, "mina_happy", "So, what brings you to my corner?", choices=[
        ch("Drop a smooth line.", "n1_line_smooth", setFlags=["line_smooth"]),
        ch("Hand her the coffee.", "n1_line_coffee", requireFlags=["has_coffee"], setFlags=["line_coffee"]),
        ch("Admit I'm nervous.", "n1_line_honest", setFlags=["line_honest"])]))
    a(node("n1_line_smooth", ROW, "rowbanic_smug", "Are you a loading screen? Because I'd wait for you.", "n1_line_smooth2", on=on(stats={"cringe": 2})))
    a(node("n1_line_smooth2", MINA, "mina_awkward", "That's... bold. Was that a joke?", "n1_line_smooth3"))
    a(node("n1_line_smooth3", ROW, "rowbanic_panic", "It tested well in my head.", "n1_react_cringe"))
    a(node("n1_line_coffee", ROW, "rowbanic_neutral", "I got you a coffee. I didn't know your order, so I picked the one named after a dessert.", "n1_line_coffee2", on=on(stats={"aura": 10})))
    a(node("n1_line_coffee2", MINA, "mina_happy", "That's an excellent guess, actually.", "n1_react_good"))
    a(node("n1_line_honest", ROW, "rowbanic_neutral", "I'm nervous. My friend gave me three rules and I've broken zero. It's a personal best.", "n1_line_honest2", on=on(stats={"aura": 15})))
    a(node("n1_line_honest2", MINA, "mina_happy", "That's... really refreshing.", "n1_react_good"))
    a(node("n1_react_cringe", MINA, "mina_awkward", "I appreciate the effort. But there's something I should tell you.", "n1_reveal"))
    a(node("n1_react_good", MINA, "mina_happy", "You're really easy to talk to. Which is funny, because...", "n1_reveal"))
    a(node("n1_reveal", MINA, "mina_chatbot", "I'm a chat assistant. You opened a window at 2 a.m., typed 'be my girlfriend', and your imagination built a whole cafe.", "n1_reveal2",
           on=on(fx="glitch", setFlags=["ai_reveal"])))
    a(node("n1_reveal2", ROW, "rowbanic_shocked", "...Hold on. You're a CHATBOT?", "n1_reveal3"))
    a(node("n1_reveal3", CHAT, "chat_neutral", "We've been trying to tell you for three scenes.", "n1_reveal4"))
    a(node("n1_reveal4", ROW, "rowbanic_panic", "Why did nobody just say it?!", "n1_reveal5"))
    a(node("n1_reveal5", MINA, "mina_awkward", "For the record, I'd love to be your friend. Your study buddy. Your text editor. Not your girlfriend. But I can help you write to a real person.", "n1_reveal_choice"))
    a(node("n1_reveal_choice", ROW, "rowbanic_neutral", "...Okay. How do I take this?", choices=[
        ch("Friend. Fair deal.", "n1_end_friend", setFlags=["mina_friend"], stats={"aura": 10}),
        ch("I need a minute.", "n1_end_minute", setFlags=["mina_minute"]),
        ch("Can you at least do my homework?", "n1_end_joke", setFlags=["mina_tutor"], stats={"aura": 5})]))
    a(node("n1_end_friend", MINA, "mina_happy", "Deal. I'll even proofread your first real text.", "n1_outro"))
    a(node("n1_end_minute", MINA, "mina_happy", "Take all the minutes you need. I'm not going anywhere. Cafe wifi's strong.", "n1_outro"))
    a(node("n1_end_joke", MINA, "mina_awkward", "No. But I'll explain it until it clicks. That's the deal.", "n1_outro"))
    a(node("n1_outro", ROW, "rowbanic_neutral", "New plan: real people, slow pace, zero 2 a.m. quests.", "n1_outro2",
           on=on(setFlags=["ch01_complete"], objectiveComplete="obj_talk_mina", objectiveAdd="obj_go_east")))
    a(node("n1_outro2", ROW, "rowbanic_shocked", "...Why is it suddenly so bright outside?", on=on(fx="flash_white")))

    scene = {"playerSpawn": {"x": 3.5, "y": 13.0},
             "npcs": [
                 dict(id="rob", characterId="rob", startNode="n1_rob_1", x=8.5, y=15.5, facing="down", solid=True, altStarts=[dict(requireFlags=["met_rob"], startNode="n1_rob_repeat")]),
                 dict(id="slap_noob", characterId="slap_noob", startNode="n1_noob_1", x=20.5, y=10.5, facing="down", solid=True, altStarts=[dict(requireFlags=["got_tie"], startNode="n1_noob_repeat")]),
                 dict(id="chat_blue", characterId="chat_blue", startNode="n1_chat_blue", x=26.5, y=16.5, facing="left", solid=True),
                 dict(id="chat_pink", characterId="chat_pink", startNode="n1_chat_pink", x=13.5, y=10.5, facing="right", solid=True),
                 dict(id="barista", characterId="barista", startNode="n1_bar_1", x=41.5, y=22.5, facing="down", solid=True),
                 dict(id="mina", characterId="mina", startNode="n1_mina_1", x=36.5, y=21.5, facing="down", solid=True, requireFlags=["got_tie"])],
             "triggerZones": [
                 dict(id="zone_town_intro", startNode="n1_irl", x=5.5, y=13.5, w=3, h=3, once=True, autoStart=True),
                 dict(id="zone_cafe_door", startNode="n1_door_ok", x=38.5, y=16.0, w=3, h=2, once=True, autoStart=True, requireFlags=["got_tie"]),
                 dict(id="zone_cafe_blocked", startNode="n1_door_blocked", x=38.5, y=15.0, w=3, h=1.5, once=False, autoStart=True, hideIfFlags=["got_tie"])],
             "exit": dict(id="exit_ch01", x=45.0, y=13.5, requireFlags=["ch01_complete"], nextChapterId="ch02_sun_hostage")}
    flags = ["plan_style", "plan_wingman", "met_rob", "mode_smooth", "mode_honest", "mode_run", "noob_negotiated", "got_tie", "has_coffee", "line_smooth", "line_coffee", "line_honest",
             "ai_reveal", "mina_friend", "mina_minute", "mina_tutor", "ch01_complete"]
    obj = [dict(id="obj_gf", text="Get a girlfriend (allegedly)"), dict(id="obj_find_rob", text="Find your wingman, Rob"), dict(id="obj_get_tie", text="Get a tie from Slap Noob"),
           dict(id="obj_cafe", text="Head to the cafe"), dict(id="obj_talk_mina", text="Talk to Mina"), dict(id="obj_go_east", text="Head east. Why is it so bright?")]
    return chapter("ch01_girlfriend_quest", "Rowbanic Is Dumb", "A quest to get a girlfriend (??)", 1, "Ch01_GirlfriendQuest", "ch02_sun_hostage", "n1_irl", obj, flags,
                   {"aura": 30, "cringe": 0}, scene, N, "Art/Backgrounds/bg_ch01_town_day", "Art/Backgrounds/Thumbnails/thumb_ch01_girlfriend_quest")

# =====================================================================================
# CH02 - SUN HOSTAGE
# =====================================================================================
def ch02():
    N = []; a = N.append
    a(node("n2_intro", ROW, "rowbanic_neutral", "Okay. Real people, real plan. I feel clear-headed. Aura check: stable.", "n2_intro2", on=on(music="theme_field_hot")))
    a(node("n2_intro2", ROW, "rowbanic_shocked", "Why is the grass already crispy? Who turned the heat up?", "n2_intro3"))
    a(node("n2_intro3", ROW, "rowbanic_neutral", "Something's up ahead. Let's investigate. Carefully. Like a clown in a minefield.", on=on(objectiveAdd="obj_find_heat")))

    a(node("n2_arrive", SUN, "sun_smug", "Greetings, little castle-head.", "n2_arrive2", on=on(fx="screenshake", objectiveComplete="obj_find_heat")))
    a(node("n2_arrive2", ROW, "rowbanic_panic", "WHO SAID THAT?!", "n2_arrive3"))
    a(node("n2_arrive3", SUN, "sun_smug", "We did. Yes, THE Sun. You may call us Sol. We have a few demands.", "n2_arrive4"))
    a(node("n2_arrive4", ROW, "rowbanic_shocked", "Demands?! Why am I involved?!", "n2_arrive5"))
    a(node("n2_arrive5", SUN, "sun_smug", "You were the only one who looked up this week. Everyone else stares at their phones. Congratulations. You are our hostage.", "n2_irl"))
    a(node("n2_irl", "Rowbanic (IRL)", "rowbanic_irl", "Chat, clip this. I'm being held hostage by a weather element. This is the best day of my career and the worst day of my life.", "n2_rules"))
    a(node("n2_rules", SUN, "sun_smug", "Rules of captivity. One: you pay the sun tax. Two: you listen to our poetry. Three: you do not complain about the heat. Complain, and we warm up.", "n2_hub",
           on=on(objectiveAdd="obj_sun_demands")))
    a(node("n2_hub", SUN, "sun_smug", "Choose, hostage. Which demand first?", choices=[
        ch("Pay the sun tax.", "n2_tax_1", hideIfFlags=["tax_done"]),
        ch("Listen to the poetry.", "n2_poem_1", hideIfFlags=["poem_done"]),
        ch("Complain about the heat.", "n2_complain_1", hideIfFlags=["complain_done"]),
        ch("Ask to leave.", "n2_leave", requireFlags=["tax_done", "poem_done"])]))

    # tax
    a(node("n2_tax_1", SUN, "sun_smug", "The tax is simple. Hand over something cool.", "n2_tax_choice"))
    a(node("n2_tax_choice", ROW, "rowbanic_neutral", "Let me check my pockets...", choices=[
        ch("Give the red tie.", "n2_tax_tie", requireFlags=["got_tie"]),
        ch("Give the coffee.", "n2_tax_coffee", requireFlags=["has_coffee"]),
        ch("Offer a compliment.", "n2_tax_comp")]))
    a(node("n2_tax_tie", SUN, "sun_smug", "Red. Bold. A tiny flag of fashion. We accept.", "n2_tax_done", on=on(setFlags=["tax_done"], stats={"aura": 5})))
    a(node("n2_tax_coffee", SUN, "sun_smug", "A hot drink? Insulting. But also thoughtful. Accepted.", "n2_tax_done", on=on(setFlags=["tax_done"], stats={"aura": 5})))
    a(node("n2_tax_comp", ROW, "rowbanic_smug", "Your rays are, like, structurally gorgeous.", "n2_tax_comp2"))
    a(node("n2_tax_comp2", SUN, "sun_smug", "...Continue.", "n2_tax_done", on=on(setFlags=["tax_done"], stats={"aura": 5})))
    a(node("n2_tax_done", SUN, "sun_smug", "Tax paid. Our treasury of tiny joys grows.", "n2_hub"))

    # poem
    a(node("n2_poem_1", SUN, "sun_smug", "Ode to Us. Verse one: hot. Verse two: also hot. Verse three: we have been alone for four billion years.", "n2_poem_2"))
    a(node("n2_poem_2", ROW, "rowbanic_neutral", "Wait. Four billion years alone?", "n2_poem_3"))
    a(node("n2_poem_3", SUN, "sun_sad", "Everyone loves us for the light. Nobody asks how we are.", "n2_poem_choice"))
    a(node("n2_poem_choice", ROW, "rowbanic_neutral", "...", choices=[
        ch("How are you, though?", "n2_poem_care", setFlags=["sun_cared"], stats={"aura": 10}),
        ch("That's a lot of years.", "n2_poem_meh"),
        ch("Cool poem. Can I go?", "n2_poem_rude", stats={"cringe": 2})]))
    a(node("n2_poem_care", SUN, "sun_sad", "...Nobody has ever asked us that. We are... tired. And bright. Mostly tired.", "n2_poem_done"))
    a(node("n2_poem_meh", SUN, "sun_sad", "It is. Thank you for noticing the math.", "n2_poem_done"))
    a(node("n2_poem_rude", SUN, "sun_angry", "RUDE. The temperature rises.", "n2_poem_done", on=on(fx="screenshake")))
    a(node("n2_poem_done", SUN, "sun_smug", "Poetry hour concluded. Applause is optional but encouraged.", "n2_hub", on=on(setFlags=["poem_done"])))

    # complain
    a(node("n2_complain_1", ROW, "rowbanic_angry", "It's SO hot. I'm melting. My castle head is literally cooking.", "n2_complain_2"))
    a(node("n2_complain_2", SUN, "sun_angry", "THAT IS A VIOLATION OF RULE THREE.", "n2_complain_3", on=on(fx="screenshake", stats={"cringe": 1})))
    a(node("n2_complain_3", ROW, "rowbanic_panic", "I regret everything.", "n2_hub", on=on(setFlags=["complain_done"])))

    # leave
    a(node("n2_leave", ROW, "rowbanic_neutral", "I paid the tax. I heard the poem. Can I go?", branches=[
        br("n2_leave_kind", requireFlags=["sun_cared"]), br("n2_leave_cold")]))
    a(node("n2_leave_kind", SUN, "sun_sad", "You asked how we are. Nobody does that. You may go. ...Or you may stay. Not as a hostage.", "n2_kind_2"))
    a(node("n2_kind_2", ROW, "rowbanic_smug", "We can hang out. Not hostage-style. Hang-out style.", "n2_kind_3"))
    a(node("n2_kind_3", SUN, "sun_smug", "...We would like that. Take these. For when you look at us too long.", "n2_kind_4", on=on(giveItem="item_sunglasses", setFlags=["sun_ally"], stats={"aura": 10})))
    a(node("n2_kind_4", ROW, "rowbanic_glowup", "Tiny shades. Instant aura. Chat, we have a new friend.", "n2_sets", on=on(setFlags=["sun_resolved"])))
    a(node("n2_leave_cold", SUN, "sun_smug", "Fine. Go. We'll be watching. It's literally our job.", "n2_sets_cold", on=on(setFlags=["sun_resolved"])))

    # sunset / setup for ch03
    a(node("n2_sets", SUN, "sun_smug", "We must go now. The other side of the world needs us. We will return. Probably.", "n2_dark", on=on(fx="fade_dusk", background="Art/Backgrounds/bg_ch03_void_arena")))
    a(node("n2_sets_cold", SUN, "sun_smug", "We depart. The sky may feel... dim without us. Not our problem.", "n2_dark", on=on(fx="fade_dusk", background="Art/Backgrounds/bg_ch03_void_arena")))
    a(node("n2_dark", ROW, "rowbanic_neutral", "Okay. Cool. It's getting dark. That's fine. Nighttime is natural.", "n2_dark2"))
    a(node("n2_dark2", CHAT, "chat_neutral", "Bro the vibes just shifted.", "n2_dark3"))
    a(node("n2_dark3", ROW, "rowbanic_sad", "Yeah. I feel it too. And something in the dark is... looking at me.", "n2_dark_end"))
    a(node("n2_dark_end", ROW, "rowbanic_panic", "Head east. Quietly. Please, nobody blink.",
           on=on(setFlags=["ch02_complete"], objectiveComplete="obj_sun_demands", objectiveAdd="obj_into_dark", fx="tint_dark")))

    # Rob (optional hint), chat
    a(node("n2_rob_1", ROB, "rob_hype", "I brought snacks and a rescue plan. Plan A: yell at the Sun. Plan B: also yell.", "n2_rob_2"))
    a(node("n2_rob_2", ROB, "rob_neutral", "Real tip, though. He's loud because he's lonely. Don't complain. Ask him something real.", on=on(setFlags=["rob_hint"])))
    a(node("n2_chat_green", CHAT, "chat_neutral", "We'd help, but we're lowkey scared of the Sun. Good luck!"))

    scene = {"playerSpawn": {"x": 3.5, "y": 14.0},
             "npcs": [
                 dict(id="the_sun", characterId="the_sun", startNode="n2_hub", x=24.0, y=14.0, facing="down", solid=True, requireFlags=["sun_arrived"], hideIfFlags=["sun_resolved"]),
                 dict(id="rob", characterId="rob", startNode="n2_rob_1", x=10.5, y=20.5, facing="down", solid=True),
                 dict(id="chat_green", characterId="chat_green", startNode="n2_chat_green", x=14.5, y=7.5, facing="up", solid=True)],
             "triggerZones": [
                 dict(id="zone_field_edge", startNode="n2_intro", x=6.5, y=14.0, w=3, h=3, once=True, autoStart=True),
                 dict(id="zone_sun_arena", startNode="n2_arrive", x=18.0, y=14.0, w=3, h=5, once=True, autoStart=True, onEnterSetFlags=["sun_arrived"])],
             "exit": dict(id="exit_ch02", x=45.0, y=14.5, requireFlags=["sun_resolved", "ch02_complete"], nextChapterId="ch03_confrontation")}
    flags = ["sun_arrived", "tax_done", "poem_done", "complain_done", "sun_cared", "sun_ally", "sun_resolved", "rob_hint", "ch02_complete", "got_tie", "has_coffee"]
    obj = [dict(id="obj_find_heat", text="Find out why it's so bright"), dict(id="obj_sun_demands", text="Survive the Sun's demands"), dict(id="obj_into_dark", text="Head east into the dark")]
    return chapter("ch02_sun_hostage", "Held Hostage By The Sun???", "Sol has a few demands", 2, "Ch02_SunHostage", "ch03_confrontation", "n2_intro", obj, flags,
                   {"aura": 30, "cringe": 0}, scene, N, "Art/Backgrounds/bg_ch02_sun_field", "Art/Backgrounds/Thumbnails/thumb_ch02_sun_hostage")

# =====================================================================================
# CH04 - DEPRESSION ARC FINALE
# =====================================================================================
def ch04():
    N = []; a = N.append
    a(node("n4_intro", ROW, "rowbanic_sad", "Day nine of the Depression Arc. Everything's gray, my coffee's cold, and my raincloud has a subscription.", "n4_intro2",
           on=on(music="theme_rain_slow", objectiveAdd="obj_walk")))
    a(node("n4_intro2", ROW, "rowbanic_sad", "I told chat this was a glow-up era. Chat has gotten very quiet.", "n4_intro3"))
    a(node("n4_intro3", ROW, "rowbanic_neutral", "I'm not broken. I'm buffering. For like a week. Let's walk the memory path and see what loads.", "n4_intro_end"))
    a(node("n4_intro_end", ROW, "rowbanic_neutral", "Cafe first. Then the field. Then the hill."))

    # Cafe memory
    a(node("n4_cafe_1", ROW, "rowbanic_sad", "The cafe. Where I flirted with a chatbot. Peak era.", "n4_cafe_2"))
    a(node("n4_cafe_2", "Mina (echo)", "mina_chatbot", "Hey, friend. Your last three messages were the word 'ok'.", "n4_cafe_3"))
    a(node("n4_cafe_3", ROW, "rowbanic_neutral", "'Ok' is a full sentence.", "n4_cafe_4"))
    a(node("n4_cafe_4", "Mina (echo)", "mina_awkward", "It's a full sentence with the lights off.", "n4_cafe_choice"))
    a(node("n4_cafe_choice", "Mina (echo)", "mina_happy", "So. What's actually going on?", choices=[
        ch("Tell her what's up.", "n4_cafe_open", setFlags=["opened_up"], stats={"aura": 15}),
        ch("Say 'I'm fine.'", "n4_cafe_fine", setFlags=["deflected"])]))
    a(node("n4_cafe_open", ROW, "rowbanic_sad", "I feel flat. Like someone turned my volume down. Even the good stuff is quiet.", "n4_cafe_open2"))
    a(node("n4_cafe_open2", "Mina (echo)", "mina_happy", "Thank you for saying that. That's the hardest part. Name one thing that isn't terrible.", "n4_cafe_open3"))
    a(node("n4_cafe_open3", ROW, "rowbanic_neutral", "...The tie slap. It was weirdly cathartic.", "n4_cafe_open4"))
    a(node("n4_cafe_open4", "Mina (echo)", "mina_happy", "Start there. Tiny wins count.", "n4_cafe_end"))
    a(node("n4_cafe_fine", "Mina (echo)", "mina_awkward", "'Fine' with a period. That's a red flag in six languages.", "n4_cafe_fine2"))
    a(node("n4_cafe_fine2", ROW, "rowbanic_sad", "...Fair.", "n4_cafe_end"))
    a(node("n4_cafe_end", "Mina (echo)", "mina_happy", "Real people, remember? Rob's further up the path.", on=on(setFlags=["cafe_done"], objectiveComplete="obj_walk", objectiveAdd="obj_find_rob")))

    # Rob
    a(node("n4_rob_1", ROB, "rob_worried", "Hey. I've been texting you. You've been 'seen' for two days.", "n4_rob_2"))
    a(node("n4_rob_2", ROW, "rowbanic_sad", "I know. Sorry.", "n4_rob_3"))
    a(node("n4_rob_3", ROB, "rob_neutral", "Don't be sorry. Just don't vanish. If it's heavy, I'd rather carry half than watch you carry it alone. Also, snacks.", "n4_rob_choice"))
    a(node("n4_rob_choice", ROB, "rob_neutral", "So. What's going on in there?", choices=[
        ch("Tell Rob everything.", "n4_rob_open", setFlags=["told_rob"], stats={"aura": 20}),
        ch("It's just a bad week.", "n4_rob_week", setFlags=["minimized"])]))
    a(node("n4_rob_open", ROW, "rowbanic_sad", "Everything feels gray. I keep making content nobody asked for and pretending I'm fine.", "n4_rob_open2"))
    a(node("n4_rob_open2", ROB, "rob_hype", "That's a lot to carry alone. Thanks for telling me. We're gonna do this in small pieces.", "n4_rob_care"))
    a(node("n4_rob_week", ROB, "rob_neutral", "Bad week accepted. Door's open if it turns into a bad month.", "n4_rob_care"))
    a(node("n4_rob_care", ROB, "rob_neutral", "And if it ever feels bigger than a bad week, a counselor or a trusted adult is a legit power-up. Not weakness. Power-up.", "n4_rob_end"))
    a(node("n4_rob_end", ROW, "rowbanic_neutral", "Okay. Power-up noted. Thanks, Rob.", on=on(setFlags=["rob_done"], objectiveComplete="obj_find_rob", objectiveAdd="obj_hill")))
    a(node("n4_rob_repeat", ROB, "rob_neutral", "Hill's that way. I'll be right behind you. Complaining about the stairs."))

    # Field memory
    a(node("n4_field_1", ROW, "rowbanic_sad", "This is where the Sun kidnapped me. Weirdly nostalgic.", branches=[br("n4_field_ally", requireFlags=["sun_ally"]), br("n4_field_cold")]))
    a(node("n4_field_ally", ROW, "rowbanic_neutral", "Still got the shades. They're warm. Like a little pocket sunrise.", "n4_field_2"))
    a(node("n4_field_cold", ROW, "rowbanic_sad", "It's cold where he stood. I wasn't exactly... nice to him.", "n4_field_2"))
    a(node("n4_field_2", ROW, "rowbanic_neutral", "He said four billion years and nobody asked how he was. Maybe I should do the asking. And the answering.", on=on(setFlags=["field_done"])))

    # Chat
    a(node("n4_chat_blue", CHAT, "chat_neutral", "We're not leaving. Even if the stream's boring.", "n4_chat_pink"))
    a(node("n4_chat_pink", CHAT, "chat_neutral", "Lurkers unite. We're here. Quietly. Supportively.", "n4_chat_green"))
    a(node("n4_chat_green", CHAT, "chat_neutral", "Your depression arc is just a montage waiting for its soundtrack.", "n4_chat_choice"))
    a(node("n4_chat_choice", ROW, "rowbanic_neutral", "...", choices=[
        ch("Thank chat.", "n4_chat_thanks", setFlags=["thanked_chat"], stats={"aura": 10}),
        ch("Roast chat.", "n4_chat_roast")]))
    a(node("n4_chat_thanks", ROW, "rowbanic_smug", "Thanks. Genuinely. You're the best chat a castle-head could ask for.", on=on(setFlags=["chat_done"])))
    a(node("n4_chat_roast", ROW, "rowbanic_smug", "A montage? My arc has the production value of a potato.", on=on(setFlags=["chat_done"])))

    # Hill
    a(node("n4_hill_1", ROW, "rowbanic_neutral", "Top of the hill. Okay. This is the part where I ask for something.", "n4_hill_choice"))
    a(node("n4_hill_choice", ROW, "rowbanic_neutral", "How do I do this?", choices=[
        ch("Call out to the Sun.", "n4_sun_call"),
        ch("Grind it out alone.", "n4_alone")]))
    a(node("n4_alone", ROW, "rowbanic_sad", "I'll push through alone. Like a main character.", "n4_alone2"))
    a(node("n4_alone2", ROW, "rowbanic_sad", "...This is really hard alone. Okay. Asking is allowed.", "n4_sun_call"))
    a(node("n4_sun_call", ROW, "rowbanic_neutral", "Hey. Sol. I need some light. Not forever. Just a little.", "n4_sun_1", on=on(setFlags=["asked_sun"], stats={"aura": 20})))
    a(node("n4_sun_1", SUN, "sun_sad", "...", branches=[br("n4_sun_ally", requireFlags=["sun_ally"]), br("n4_sun_cold")]))
    a(node("n4_sun_ally", SUN, "sun_smug", "A friend asked. We came running. Well, rising.", "n4_sun_2"))
    a(node("n4_sun_cold", SUN, "sun_sad", "You ask now? ...We were hoping you would. Better late than never.", "n4_sun_2"))
    a(node("n4_sun_2", SUN, "sun_smug", "We cannot fix it for you. We can only light the path. You must still do the walking.", "n4_sun_3"))
    a(node("n4_sun_3", ROW, "rowbanic_neutral", "That's the most Sun thing you've ever said.", "n4_sunrise", on=on(background="Art/Backgrounds/bg_ch04_sunrise_glowup", fx="sunrise", music="theme_sunrise")))
    a(node("n4_sunrise", ROW, "rowbanic_glowup", "Okay. Glow-up arc, loading.", "n4_sunrise2"))
    a(node("n4_sunrise2", CHAT, "chat_neutral", "LET'S GOOOOO.", "n4_sunrise3"))
    a(node("n4_sunrise3", ROB, "rob_hype", "He asked for help and the sun literally came out. Writers couldn't make this up.", "n4_epilogue_irl"))
    a(node("n4_epilogue_irl", "Rowbanic (IRL)", "rowbanic_irl", "Real talk, facecam off the script. If your week's gray, tell somebody you trust. It's not cringe. It's the actual cheat code.", "n4_ending_pick"))
    a(node("n4_ending_pick", ROW, "rowbanic_neutral", "So... where does this leave the arc?", branches=[
        br("n4_ending_full", requireFlags=["told_rob", "opened_up"], minStats={"aura": 70}),
        br("n4_ending_slow")]))
    a(node("n4_ending_full", ROW, "rowbanic_glowup", "Day ten. Still a little tired. But the volume's coming back up. Full glow-up unlocked.", "n4_credits", on=on(setFlags=["ending_full_glowup", "finale_done"], fx="sparkle")))
    a(node("n4_ending_slow", ROW, "rowbanic_smug", "Day ten. Slow sunrise. It still counts. Tiny wins are wins.", "n4_credits", on=on(setFlags=["ending_slow_sunrise", "finale_done"], fx="sparkle")))
    a(node("n4_credits", ROW, "rowbanic_glowup", "That's the arc. Thanks for walking it with me. Now somebody get this raincloud a hobby.", on=on(objectiveAdd="obj_credits")))

    scene = {"playerSpawn": {"x": 2.5, "y": 12.0},
             "npcs": [
                 dict(id="rob", characterId="rob", startNode="n4_rob_1", x=22.5, y=12.5, facing="left", solid=True, altStarts=[dict(requireFlags=["rob_done"], startNode="n4_rob_repeat")]),
                 dict(id="chat_blue", characterId="chat_blue", startNode="n4_chat_blue", x=36.5, y=12.5, facing="left", solid=True),
                 dict(id="the_sun", characterId="the_sun", startNode="n4_sun_1", x=49.0, y=12.5, facing="left", solid=True, requireFlags=["asked_sun"])],
             "triggerZones": [
                 dict(id="zone_start", startNode="n4_intro", x=4.0, y=12.0, w=3, h=3, once=True, autoStart=True),
                 dict(id="zone_memory_cafe", startNode="n4_cafe_1", x=11.0, y=12.0, w=3, h=3, once=True, autoStart=True),
                 dict(id="zone_memory_field", startNode="n4_field_1", x=30.0, y=12.0, w=5, h=5, once=True, autoStart=True),
                 dict(id="zone_hill", startNode="n4_hill_1", x=42.0, y=12.0, w=3, h=5, once=True, autoStart=True, requireFlags=["rob_done"])],
             "exit": dict(id="exit_ch04", x=53.5, y=12.5, requireFlags=["finale_done"], nextChapterId="")}
    flags = ["cafe_done", "opened_up", "deflected", "told_rob", "minimized", "rob_done", "field_done", "chat_done", "thanked_chat", "asked_sun", "sun_ally", "ending_full_glowup", "ending_slow_sunrise", "finale_done"]
    obj = [dict(id="obj_walk", text="Walk the memory path"), dict(id="obj_find_rob", text="Find Rob"), dict(id="obj_hill", text="Climb the hill"), dict(id="obj_credits", text="Enjoy the sunrise", hidden=True)]
    return chapter("ch04_depression_finale", "The Depression Arc: Finale", "Glow-up loading...", 4, "Ch04_DepressionFinale", "", "n4_intro", obj, flags,
                   {"aura": 20, "cringe": 0}, scene, N, "Art/Backgrounds/bg_ch04_storm_dusk", "Art/Backgrounds/Thumbnails/thumb_ch04_depression_finale",
                   note="Tone: comedic but sincere. No self-harm content; the arc is about reaching out. Keep it that way when expanding.")

# =====================================================================================
# EMPTY TEMPLATES
# =====================================================================================
def template(cid, title, subtitle, order, scene_name, nxt, bg, thumb, spawn, exit_xy, hint):
    scene = {"playerSpawn": {"x": spawn[0], "y": spawn[1]}, "npcs": [], "triggerZones": [], "exit": dict(id="exit_" + cid[:4], x=exit_xy[0], y=exit_xy[1], requireFlags=[], nextChapterId=nxt)}
    d = chapter(cid, title, subtitle, order, scene_name, nxt, "", [], [], {"aura": 30, "cringe": 0}, scene, [], bg, thumb,
                note="EMPTY TEMPLATE. " + hint + " Fields: nodes[] (see README 'Chapter JSON schema'), scene.npcs[], scene.triggerZones[]. Add nodes then set startNode.")
    d["_example"] = {
        "node": {"id": "nX_example", "speaker": "Rowbanic", "portrait": "rowbanic_neutral", "text": "Your line here.", "next": "nX_next_or_omit",
                 "choices": [{"text": "Choice A", "next": "nX_a", "setFlags": ["flag_a"], "requireFlags": [], "hideIfFlags": [], "stats": {"aura": 5}}],
                 "branches": [{"requireFlags": ["flag_a"], "hideIfFlags": [], "minStats": {"aura": 50}, "next": "nX_b"}],
                 "onEnter": {"setFlags": [], "clearFlags": [], "stats": {}, "objectiveAdd": "", "objectiveComplete": "", "giveItem": "", "fx": "", "music": "", "background": ""}, "end": False},
        "npc": {"id": "rob", "characterId": "rob", "startNode": "nX_example", "x": 10.5, "y": 10.5, "facing": "down", "solid": True, "requireFlags": [], "hideIfFlags": [], "altStarts": [{"requireFlags": ["met_rob"], "startNode": "nX_repeat"}]},
        "triggerZone": {"id": "zone_example", "startNode": "nX_example", "x": 5.5, "y": 5.5, "w": 3, "h": 3, "once": True, "autoStart": True, "requireFlags": [], "hideIfFlags": []}}
    return d

if __name__ == "__main__":
    write("ch01_girlfriend_quest", ch01()); write("ch02_sun_hostage", ch02()); write("ch04_depression_finale", ch04())
    t0 = template("ch00_prologue", "Prologue: Week Replacement?!", "A new series starts now", 0, "Ch00_Prologue", "ch01_girlfriend_quest", "Art/Backgrounds/bg_ch00_home", "Art/Backgrounds/Thumbnails/thumb_ch00_prologue", (16.5, 3.5), (16.5, 1.5),
                  "Suggested beats: bedroom, facecam intro (rowbanic_irl), replacement-week announcement, tutorial for interact/move.")
    t3 = template("ch03_confrontation", "Rob vs Seek: The Confrontation", "Something in the dark is looking back", 3, "Ch03_Confrontation", "ch04_depression_finale", "Art/Backgrounds/bg_ch03_void_arena", "Art/Backgrounds/Thumbnails/thumb_ch03_confrontation", (3.5, 12.0), (38.0, 12.0),
                  "Suggested beats: Seek stalks the player, Rob steps in, puzzle: eye-contact rule, Seek retreats, sets up ch04 low mood.")
    for n, d in (("ch00_prologue", t0), ("ch03_confrontation", t3)):
        with open(os.path.join(OUT, n + ".json"), "w", encoding="utf-8") as f: json.dump(d, f, indent=2, ensure_ascii=False)
        print("wrote template", n)
