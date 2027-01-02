"""Extracts the chosen weapons from Izayo's weapon pack (Nexus 12005, v1.1.0.4) into 7D3.0_IzzyMini_Assets.
The output is Izayo's work: it stays OUTSIDE this public repo. Our own changes live in ../ZZ_NewIzzyGuns.
Usage: python extract.py <folder holding the download>            settings files only
       python extract.py <folder holding the download> --assets   also copy models, sounds and icons (1.1 GB)
Output: <folder>/build/7D3.0_IzzyMini_Assets. To add a weapon, add it to GUNS."""
import copy, glob, os, re, shutil, sys
import xml.etree.ElementTree as E
ROOT = sys.argv[1].replace("\\", "/").rstrip("/")
SRC = ROOT + "/7D2D IZYNewWeaponPack 1.0 for 7d2d 3.0+/Mods"
PACK, VM, GL = SRC+"/7D3.0_Izayo_WeaponPack", SRC+"/0-7D3.0_Izayo_Visible_Mods_V2_mod", SRC+"/0-7D3.0_Izayo_Visible_FPV_Gloves_V2_mod"
ASSETS = ROOT+"/build/7D3.0_IzzyMini_Assets"
ANAME, VERSION = "IzzyMini_Assets", "1.3.0"
GUNS = """IZYgunT3APSubmachinegunSMGAR57 IZYgunT2PistolVP70BurstfireAutomaticPistol IZYgunT3APPistolFiveSeven57
IZYgunT2DeadEyeSniperRifleMarksManRifle762SKSrifle IZYgunT3ShotgunAutoshotgunM1014benelliM4SG IZYgunT3AutomaticRifleCarbineG36C
IZYgunT4AutomaticRifleLightMachinegunLMGANM2M1919StingerMG IZYgunT2ShotgunAutoshotgunWaltherShotgunSG
IZYmeleeweaponBatonIntelStunT4ElectricRocketFlail
IZYgunT5AutomaticRifleHeavyMachinegunStationaryM2BrowningHB50cal""".split()
AMMO = ["ammo50caliberBullet"]   # items to copy that are not held in the hand
KITS = ["IZYmodTier2UpgradeKitUK2", "IZYmodTier3UpgradeKitUK3"]
BUNDLES = [(PACK,"IZY_AIO2_Weapon_Resources_Main"),(PACK,"Addon_Muzzleflash"),(VM,"IZY_All_Fire_Sounds"),(VM,"IZY_Casing_hitGround_sounds"),
           (VM,"IZY_Melee_Bash_sound_resource"),(VM,"IZY_HeadshotSound_resource"),(VM,"modded_silent_denied"),(VM,"NHK_fire_sound"),(GL,"IZY_Skinchanger_FP")]
# names that also exist, with different content, in the older Izzy packs (the game ignores capitals in sound names)
SOUND_PREFIX = "NIG_"
RENAME_SOUNDS = {"low_ammo_fire_01","low_ammo_fire_02","low_ammo_fire_03","low_ammo_fire_04","low_ammo_fire_05","UniSMG2_fire","SturmRifle_fire","SturmRifle_silen_fire","UniSMG1_fire","UniSMG3_fire","UniPISTOL1_fire"}
# the older Visible Mods pack already supplies these icons
SHARED_ICONS = {"IZYadvancegunrepairkit.png","IZYmodPistolHoldstyle01.png","IZYmodPistolHoldstyle02.png","Notready_ICON.png","modGunReflexSightA.png","modGunReflexSightB.png"}
RENAME_BUFFS = {"IZYGun_Barrel_Smoke_01": "NIG_Barrel_Smoke_01"}

def load(p): return E.parse(p).getroot()
def el(tag, text=None, **a):
    e = E.Element(tag, {k.rstrip('_'): v for k, v in a.items()}); e.text = text; return e
def add(parent, *kids):
    for k in kids: parent.append(k)
    return parent
def csv_map(v, f): return ",".join(f(x.strip()) for x in v.split(","))

def fix(e):
    """Point assets at the assets mod and apply the renames."""
    for x in e.iter():
        for k, v in list(x.attrib.items()):
            v = v.replace("@modfolder:", "@modfolder(%s):" % ANAME)
            if k == "buff": v = csv_map(v, lambda b: RENAME_BUFFS.get(b, b))
            snd = k == "sound" or (k == "value" and x.tag == "property" and x.get("name","").lower().startswith("sound"))
            if snd or (x.tag == "SoundDataNode" and k == "name"):
                v = csv_map(v, lambda s: SOUND_PREFIX+s if s in RENAME_SOUNDS else s)
            x.set(k, v)
    if e.tag == "buff" and e.get("name") in RENAME_BUFFS: e.set("name", RENAME_BUFFS[e.get("name")])
    return e

# buffs that fix up arms and, for the M2, the hands and stand in third person
VIEW_BUFFS = {"IZYarmorscheckOutfit00", "IZY_HMG_gloves_fix_CD", "IZYGun_M2_Stand"}

def view_switch(holder):
    """The game no longer re-creates the held item on a 1st/3rd person switch. Repeat each show/hide (and the
    sleeve check) on onSelfChangedView; ZZ_ModPatchIzzy's DLL fires that event on the held gun."""
    for g in list(holder):
        if g.tag != "effect_group": continue
        gv = any(r.get("name","").endswith("IsFPV") for r in g.findall("requirement"))
        for t in list(g.findall("triggered_effect")):
            if t.get("trigger") != "onSelfHoldingItemCreated": continue
            tv = gv or any(r.get("name","").endswith("IsFPV") for r in t.findall("requirement"))
            if tv and (t.get("action") == "SetTransformActive" or t.get("buff") in VIEW_BUFFS):
                c = copy.deepcopy(t); c.set("trigger", "onSelfChangedView"); g.append(c)

def refs(e):
    return {b.strip() for x in e.iter() if x.get("buff") for b in x.get("buff").split(",")}

def sounds_of(e):
    o = set()
    for x in e.iter():
        if x.get("sound"): o.add(x.get("sound"))
        if x.tag == "property" and x.get("name","").lower().startswith("sound") and x.get("value"): o |= {s.strip() for s in x.get("value").split(",")}
    return o

def save(root, name):
    E.indent(root, "\t"); p = ASSETS+"/Config/"+name; os.makedirs(os.path.dirname(p), exist_ok=True)
    E.ElementTree(root).write(p, encoding="utf-8", xml_declaration=True)

def main():
    need_sounds = set()
    buffs = {}
    for m in (GL, VM, PACK):
        for b in load(m+"/Config/buffs.xml").iter("buff"):
            if b.get("name"): buffs[b.get("name")] = (m, b)
    # ---- items
    src = {i.get("name"): i for i in load(PACK+"/Config/items.xml").iter("item")}
    items = E.Element("configs"); app = el("append", xpath="/items"); items.append(app)
    queue = []
    for g in GUNS:
        it = copy.deepcopy(src[g]); queue += refs(it); need_sounds |= sounds_of(it)
        # first and third person bodies: the source only hides the wrong one when the gun is drawn in third person
        first = "FPV_GROUP" if "IZYCL" in next(p.get("value") for p in it if p.get("name") == "Tags").split(",") else "0_FPV"   # the M2's first person part has another name
        for fpv, a, b in (("IsFPV","true","false"), ("!IsFPV","false","true")):
            it.append(add(el("effect_group", tiered="false"), el("requirement", name=fpv),
                *[el("triggered_effect", trigger="onSelfChangedView", action="SetTransformActive", active=s, parent_transform="#HeldItemRoot", transform_path=t) for t, s in ((first,a),("0_3rdPV",b))]))
        view_switch(it); app.append(fix(it))
    for n in AMMO: app.append(fix(copy.deepcopy(src[n])))
    for a in load(GL+"/Config/items.xml").findall("append"):       # armour pieces: tell the new arms which sleeves to show
        if "@name='armor" in a.get("xpath"): items.append(fix(copy.deepcopy(a))); queue += refs(a)
    # ---- item_modifiers
    mods = E.Element("configs")
    for a in load(VM+"/Config/item_modifiers.xml").findall("append"):
        m = re.search(r"@name='([^']+)'", a.get("xpath"))
        if not m or m.group(1).startswith("IZYmod"): continue
        out = el("append", xpath=a.get("xpath"))
        for g in a.findall("effect_group"):
            g = copy.deepcopy(g)
            if "CustomController" not in E.tostring(g, encoding="unicode"):   # never touch the older packs' guns
                g.insert(0, el("requirement", name="HoldingItemHasTags", tags="CustomController"))
            for p in [p for p in g.iter("passive_effect")]: assert g.find("requirement") is not None
            out.append(g)
        if len(out): view_switch(out); mods.append(fix(out)); queue += refs(out); need_sounds |= sounds_of(out)
    for a in load(PACK+"/Config/item_modifiers.xml").findall("append"):
        if "IZYmod" in a.get("xpath"): continue
        ov = [copy.deepcopy(o) for o in a.findall("item_property_overrides") if o.get("name") in GUNS]
        if ov:
            o = add(el("append", xpath=a.get("xpath")), *ov); need_sounds |= sounds_of(o); mods.append(fix(o))
    # the two upgrade kits, with the upgraded models of our guns
    ka = el("append", xpath="/item_modifiers"); mods.append(ka)
    for k in load(VM+"/Config/item_modifiers.xml").iter("item_modifier"):
        if k.get("name") not in KITS: continue
        k = copy.deepcopy(k)
        for a in load(PACK+"/Config/item_modifiers.xml").findall("append"):
            if "'%s'" % k.get("name") in a.get("xpath"): add(k, *[copy.deepcopy(o) for o in a.findall("item_property_overrides") if o.get("name") in GUNS])
        view_switch(k); queue += refs(k); need_sounds |= sounds_of(k); ka.append(fix(k))
    # ---- buffs (arms mod complete, plus whatever the guns reach)
    bx = E.Element("configs"); ba = el("append", xpath="/buffs")
    keep = {n for n, (m, _) in buffs.items() if m == GL}; queue += keep
    while queue:
        b = queue.pop()
        if b in keep and b not in {n for n, (m, _) in buffs.items() if m == GL}: continue
        if b in buffs:
            new = refs(buffs[b][1]) - keep; keep.add(b); queue += new
    for n, (m, b) in buffs.items():
        if n not in keep: continue
        b = copy.deepcopy(b); need_sounds |= sounds_of(b)
        ba.append(fix(b))
    for a in load(GL+"/Config/buffs.xml").findall("append"):
        if "buffStatusCheck01" in a.get("xpath"): bx.append(copy.deepcopy(a))
    bx.append(ba)
    # ---- game events the guns call (the M2 uses them to take a round from the inventory)
    used = {x.get("event") for r in (items, mods, bx) for x in r.iter("triggered_effect") if x.get("event")}
    gx = E.Element("configs"); ga = el("append", xpath="/gameevents"); gx.append(ga)
    for q in load(PACK+"/Config/gameevents.xml").iter("action_sequence"):
        if q.get("name") in used: ga.append(copy.deepcopy(q))
    # ---- status icons of the copied buffs
    os.makedirs(ASSETS+"/UIAtlases/UIAtlas", exist_ok=True)
    for i in {b.get("icon") for b in ba if b.get("icon")}:
        if os.path.exists(PACK+"/UIAtlases/UIAtlas/"+i+".png"): shutil.copy2(PACK+"/UIAtlases/UIAtlas/"+i+".png", ASSETS+"/UIAtlases/UIAtlas/")
    # ---- sounds
    sx = E.Element("configs"); sa = el("append", xpath="/Sounds"); sx.append(sa)
    for s in load(VM+"/Config/sounds.xml").iter("SoundDataNode"):
        n = s.get("name")
        if n in need_sounds and n not in ("IZYCasing_hit_ground","IZYShell_hit_ground"):   # identical in the older pack
            sa.append(fix(copy.deepcopy(s)))
    # ---- recipes / progression
    rx = E.Element("configs"); ra = el("append", xpath="/recipes"); rx.append(ra)
    for r in load(PACK+"/Config/recipes.xml").iter("recipe"):
        if r.get("name") in GUNS: ra.append(copy.deepcopy(r))
    px = E.Element("configs")
    for a in load(PACK+"/Config/progression.xml").findall("append"):
        kids = [copy.deepcopy(k) for k in a if k.get("item") in GUNS or k.get("tags") in GUNS]
        if kids: px.append(add(el("append", xpath=a.get("xpath")), *kids))
    for r, n in ((items,"items.xml"),(mods,"item_modifiers.xml"),(bx,"buffs.xml"),(sx,"sounds.xml"),(rx,"recipes.xml"),(px,"progression.xml"),(gx,"gameevents.xml")): save(r, n)
    loc = open(PACK+"/Config/Localization.csv", encoding="utf-8-sig").read().splitlines()
    keys = set(GUNS) | {g+"Desc" for g in GUNS} | set(AMMO) | set(KITS) | {k+"Desc" for k in KITS}
    with open(ASSETS+"/Config/Localization.csv", "w", encoding="utf-8", newline="\r\n") as f:
        f.write("\n".join([next(l for l in loc if l.startswith("Key,"))]+[l for l in loc if l.split(",")[0] in keys])+"\n")
    r = E.Element("xml")
    add(r, el("Name", value=ANAME), el("DisplayName", value="Izzy Mini Assets"), el("Description", value="Selected weapons by Izayo (models, sounds, icons, settings). Personal use. Needs ZZ_NewIzzyGuns."), el("Author", value="Izayo"), el("Version", value=VERSION), el("Website", value="https://www.nexusmods.com/7daystodie/mods/12005"))
    E.indent(r, "\t"); E.ElementTree(r).write(ASSETS+"/ModInfo.xml", encoding="utf-8", xml_declaration=True)
    if "--assets" in sys.argv:
        os.makedirs(ASSETS+"/Resources", exist_ok=True); os.makedirs(ASSETS+"/UIAtlases/ItemIconAtlas", exist_ok=True)
        for m, b in BUNDLES: shutil.copy2("%s/Resources/%s.unity3d" % (m, b), ASSETS+"/Resources/")
        for m in (GL, VM, PACK):
            for p in glob.glob(m+"/UIAtlases/ItemIconAtlas/*.png"):
                if os.path.basename(p) not in SHARED_ICONS: shutil.copy2(p, ASSETS+"/UIAtlases/ItemIconAtlas/")
    print("buffs", len(ba), "sounds", len(sa), "modifier ops", len(mods), "armour ops", len(items)-1, "game events", len(ga))
main()
