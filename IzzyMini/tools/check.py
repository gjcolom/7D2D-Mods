"""Offline check: applies vanilla + every installed mod + our two folders in load order, without starting the game.
Usage: python check.py <game folder> <assets mod folder> <patch mod folder> [--bundles] [--dump <folder>]
  --bundles  also open the models and check that every asset we refer to exists (slow; needs UnityPy)
  --dump     write the merged XML files to a folder
Needs lxml."""
import copy, glob, os, re, sys
from lxml import etree as E
arg = sys.argv[1:]
GAME, ASSETS, PATCH = ([a.replace("\\", "/").rstrip("/") for a in arg[:3]]+[""]*3)[:3]
FILES = "items item_modifiers buffs sounds loot traders recipes progression gameevents".split()
P = E.XMLParser(remove_comments=True, huge_tree=True)
bad = 0
def err(*a):
    global bad; bad += 1; print("PROBLEM", *a)
def split(v): return {x.strip() for x in (v or "").split(",") if x.strip()}

def apply(root, op, who, log):
    t = op.tag.lower()
    if t in ("conditional", "include"): log.append((who, "SKIPPED "+t)); return
    xp = op.get("xpath")
    if not xp: return
    m = re.search(r"/@([\w]+)$", xp); a = m and m.group(1); base = xp[:m.start()] if m else xp
    try: nodes = root.getroottree().xpath(base)
    except Exception as e: log.append((who, "BAD %s %s" % (xp, e))); return
    if a: nodes = [n for n in nodes if n.get(a) is not None]
    if not nodes: log.append((who, t+" NO MATCH "+xp)); return
    for n in nodes:
        txt = (op.text or "").strip()
        if a:
            if t == "set": n.set(a, txt)
            elif t == "append": n.set(a, n.get(a)+txt)
            elif t == "prepend": n.set(a, txt+n.get(a))
            elif t == "csv":
                l = [x for x in n.get(a).split(",") if x]
                for x in txt.split(","):
                    x = x.strip()
                    if op.get("op") == "add" and x not in l: l.append(x)
                    if op.get("op") == "remove" and x in l: l.remove(x)
                n.set(a, ",".join(l))
            elif t in ("remove", "removeattribute"): del n.attrib[a]
            continue
        k = [copy.deepcopy(c) for c in op]
        if t == "append": n.extend(k)
        elif t == "insertafter":
            for c in reversed(k): n.addnext(c)
        elif t == "insertbefore":
            for c in k: n.addprevious(c)
        elif t == "remove":
            if n.getparent() is not None: n.getparent().remove(n)
        elif t == "set":
            for c in list(n): n.remove(c)
            n.text = op.text; n.extend(k)
        elif t == "setattribute": n.set(op.get("name"), txt)

def merge(folders, ours=()):
    """folders: {name: path}. Applied in name order, like the game."""
    M = {}
    for f in FILES:
        r = E.parse(GAME+"/Data/Config/"+f+".xml", P).getroot(); log = []
        for d in sorted(folders, key=str.lower):
            p = folders[d]+"/Config/"+f+".xml"
            if not os.path.exists(p): continue
            try: pr = E.parse(p, P).getroot()
            except Exception as e: err("parse", d, f, e); continue
            for op in pr: apply(r, op, d, log)
        M[f] = r
        mine = [l for l in log if l[0] in ours]
        if ours: print("%-15s ours not matching: %d   other mods not matching: %d" % (f, len(mine), len(log)-len(mine)))
        for l in mine: err(f, l)
    return M

def prop(item, name):
    return next((p.get("value") for p in reversed(item.findall("property")) if p.get("name") == name), None)   # the last one wins, as in the game
def find(M, name): return next(i for i in M["items"].iter("item") if i.get("name") == name)
def accepted(M, gun):
    """Names of the mods that fit the gun."""
    tags = split(prop(find(M, gun), "Tags"))
    return {m.get("name") for m in M["item_modifiers"].iter("item_modifier")
            if split(m.get("installable_tags")) & tags and not split(m.get("blocked_tags")) & tags}
def installed():
    return {d: GAME+"/Mods/"+d for d in os.listdir(GAME+"/Mods") if os.path.exists(GAME+"/Mods/"+d+"/ModInfo.xml")}

def main():
    an, pn = os.path.basename(ASSETS), os.path.basename(PATCH)
    dirs = installed(); dirs[an] = ASSETS; dirs[pn] = PATCH
    M = merge(dirs, (an, pn))
    if "--dump" in arg:
        out = arg[arg.index("--dump")+1]; os.makedirs(out, exist_ok=True)
        for f in FILES: E.indent(M[f], "\t"); E.ElementTree(M[f]).write(out+"/"+f+".xml", encoding="utf-8")
    om = {}
    for f in FILES:
        om[f] = E.Element("both")
        for d in (ASSETS, PATCH):
            if os.path.exists(d+"/Config/"+f+".xml"): om[f].append(E.parse(d+"/Config/"+f+".xml", P).getroot())
    guns = [i.get("name") for a in om["items"].iter("append") if a.get("xpath") == "/items" for i in a.findall("item")]
    print("weapons:", len(guns))
    def names(f, t): return [x.get("name") for x in M[f].iter(t) if x.get("name")]
    items, buffs, snds = names("items", "item"), set(names("buffs", "buff")), {s.lower() for s in names("sounds", "SoundDataNode")}
    for f, t in (("items", "item"), ("buffs", "buff"), ("sounds", "SoundDataNode"), ("loot", "lootgroup")):
        al = [n.lower() for n in names(f, t)]
        mine = guns if f == "items" else [x.get("name") for x in om[f].iter(t) if x.get("name")]
        for n in mine:
            if al.count(n.lower()) != 1: err("duplicate", f, n, al.count(n.lower()))
    events = set(names("gameevents", "action_sequence"))
    vs = E.parse(GAME+"/Data/Config/items.xml", P).getroot()
    vanilla_refs = {x.get("value").lower() for x in vs.iter("property") if x.get("value")} | {x.get("sound").lower() for x in vs.iter() if x.get("sound")}
    for f in ("items", "item_modifiers", "buffs"):
        for x in om[f].iter():
            if x.get("event") and x.get("action") == "CallGameEvent" and x.get("event") not in events: err("unknown game event", x.get("event"), f)
            for b in split(x.get("buff")):
                if b not in buffs: err("unknown buff", b, f)
            s = split(x.get("sound"))
            if x.tag == "property" and x.get("name", "").lower().startswith("sound"): s |= split(x.get("value"))
            for q in s:
                if q.lower() in snds: continue
                if q.lower() in vanilla_refs: print("note: sound without an entry, but vanilla items use it the same way:", q)
                else: err("unknown sound", q, f)
    its, seen = set(items), set()
    for lg in M["loot"].iter("lootgroup"):
        for i in lg.findall("item"):
            if i.get("group", "").startswith("groupNIG") and i.get("group") not in seen: err("loot group used before it exists", i.get("group"))
        seen.add(lg.get("name"))
    icons = {os.path.basename(p)[:-4] for d in list(dirs.values()) for p in glob.glob(d+"/UIAtlases/ItemIconAtlas/*.png")}
    loc = {}; vloc = {l.split(",")[0] for n in ("csv", "txt") for p in glob.glob(GAME+"/Data/Config/Localization."+n) for l in open(p, encoding="utf-8-sig", errors="replace")}
    for d in sorted(dirs, key=str.lower):
        for p in glob.glob(dirs[d]+"/Config/Localization.*"):
            for l in open(p, encoding="utf-8-sig", errors="replace"): loc[l.split(",")[0]] = l
    for g in guns:
        i = find(M, g)
        for p in i.iter("property"):
            if p.get("name") in ("Magazine_items", "RepairTools"):
                for a in split(p.get("value")):
                    if a not in its: err("unknown item", g, p.get("name"), a)
        rec = [r for r in M["recipes"].iter("recipe") if r.get("name") == g]
        for r in rec:
            for q in r.iter("ingredient"):
                if q.get("name") not in its: err("unknown ingredient", g, q.get("name"))
        if (prop(i, "CustomIcon") or g) not in icons: err("icon", g)
        for k in (g, prop(i, "DescriptionKey") or g+"Desc"):
            if k not in loc and k not in vloc: err("no text for", k)
        groups = [l.get("name") for l in M["loot"].iter("lootgroup") for x in l.findall("item") if x.get("name") == g]
        ok = [x.get("name") or "" for x in M["loot"].iter("lootgroup") if any(y.get("group") in groups for y in x.findall("item"))]
        tr = [(x.get("quality"), x.get("prob")) for x in M["traders"].iter("item") if x.get("name") == g]
        print("%s\n   repair %s | trader %s %s | recipes %d | loot %s" % (g, prop(i, "RepairTools"), prop(i, "TraderStageTemplate"), tr, len(rec), sorted(set(groups+ok))))
    refs = set()
    for f in om:
        for x in om[f].iter():
            for v in x.attrib.values():
                m = re.match(r"#?@modfolder\(([^)]*)\):Resources/([^?]+)(?:\?(.+))?", v)
                if "@modfolder" in v and not m: err("path form", v)
                if m: refs.add(m.groups())
    mod = E.parse(ASSETS+"/ModInfo.xml").getroot().find("Name").get("value")
    bn = {}
    if "--bundles" in arg:
        import UnityPy
        for p in glob.glob(ASSETS+"/Resources/*.unity3d"):
            bn[os.path.basename(p).lower()] = {q.lower().split("/")[-1].rsplit(".", 1)[0] for q in UnityPy.load(p).container.keys()}
    for m, f, a in sorted(refs, key=str):
        if m != mod: err("mod name", m)
        if not os.path.exists(ASSETS+"/Resources/"+f):
            print("note: file not in the assets folder:", f) if not a else err("bundle missing", f)
        elif a and bn and re.sub(r"\.prefab$", "", a.lower()) not in bn[f.lower()]: err("asset missing", f, a)
    print("asset references:", len(refs), "(checked in the bundles)" if bn else "(names only)")
    print("PROBLEMS:", bad)
if __name__ == "__main__": main()
