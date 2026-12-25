#!/usr/bin/env python3
"""Generate the Config XML for MakeCraftingRelevantAgain_ModQuality from the perk table.

Usage:
    python3 gen_modquality.py <table.csv> <vanilla Data/Config dir> <output mod folder>

The CSV is MOD_PERK_TABLE_Modified.ods exported with LibreOffice (comma separated,
UTF-8, quoted text). Columns (by header text, order doesn't matter):
    Governing perk(s) - highest wins   (only on the first row of each mod)
    b (Q1 cost, today)
    a (added per quality step)
    mod id (don't edit)
    ingredient id (don't edit)

Rules (see DESIGN.md, part 1):
  * Crafted quality = 1 + highest level among the mod's governing perks (perk 0 = Q1 ... perk 5 = Q6).
    For each step k = 1..5 there is one CraftingTier +1 effect that applies when ANY of the
    governing perks is at level k or higher, so several perks never add up.
  * Exception: perks in PERK_QUALITY use their own map (Master Chef: perk 1/2/3 = Q2/Q4/Q6).
  * Workstation tools (grill, pot, anvil, bellows) are rows too. Vanilla forces their recipes to tier 1
    (CraftingTier base_set) and adds an old +25% cost; both are removed and b = what vanilla really
    charged, written as the recipe's base count.
  * Ingredient cost at quality q = b + a*(q-1). Vanilla recipe effect_group pattern:
    CraftingIngredientCount level="2,6" value="a,5a" (linear in between, nothing at Q1).
"""
import csv
import sys
import xml.etree.ElementTree as ET
from collections import OrderedDict
from pathlib import Path

PERK_IDS = {
    "Gunslinger": "perkGunslinger",
    "Dead Eye": "perkDeadEye",
    "Machine Gunner": "perkMachineGunner",
    "Boomstick": "perkBoomstick",
    "Archery": "perkArchery",
    "The Huntsman": "perkTheHuntsman",
    "Physician": "perkPhysician",
    "Deep Cuts": "perkDeepCuts",
    "Javelin Master": "perkJavelinMaster",
    "Pummel Pete": "perkPummelPete",
    "Skull Crusher": "perkSkullCrusher",
    "Brawler": "perkBrawler",
    "Electrocutioner": "perkElectrocutioner",
    "Miner 69'r": "perkMiner69r",
    "Salvage Operations": "perkSalvageOperations",
    "Grease Monkey": "perkGreaseMonkey",
    "Better Barter": "perkBetterBarter",
    "Robotics Inventor": "perkTurrets",
    "Advanced Engineering": "perkAdvancedEngineering",
    "Master Chef": "perkMasterChef",
}

# Craftable quality at perk level 0, 1, 2, ... Default for 5-level perks: 1..6.
# Master Chef has only 3 levels; user rule 2026-12-25: its levels cost 1/2/3 skill points, so
# 1 = Q2, 2 = Q4, 3 = Q6 (Q3/Q5 still come from loot and traders).
DEFAULT_QUALITY = [1, 2, 3, 4, 5, 6]
PERK_QUALITY = {
    "perkMasterChef": [1, 2, 4, 6],
}

# Vanilla recipe effects that fight our system; removed from recipes we touch.
# (Workstation tools carry CraftingTier base_set 1, which would override the perk tiers, and an
# old CraftingIngredientCount perc_add whose tier-1 value is folded into b instead.)
def vanilla_conflicts(rec):
    out = []
    for g in rec.findall("effect_group"):
        for pe in g.findall("passive_effect"):
            n, op = pe.get("name"), pe.get("operation")
            if (n == "CraftingTier" and op == "base_set") or (n == "CraftingIngredientCount" and op == "perc_add"):
                out.append(pe)
    return out


def tier1_perc(rec, ing):
    """Vanilla perc_add on this ingredient at crafting tier 1 (the tier vanilla locks these recipes to)."""
    total = 0.0
    for pe in vanilla_conflicts(rec):
        if pe.get("name") != "CraftingIngredientCount" or ing not in pe.get("tags", "").split(","):
            continue
        levels = [float(x) for x in pe.get("level", "0").split(",")]
        values = [float(x) for x in pe.get("value", "0").split(",")]
        if 1.0 in levels:
            total += values[levels.index(1.0)]
        else:
            sys.exit(f"{rec.get('name')}: can't read vanilla tier-1 value of {pe.attrib}")
    return total

HOST_XPATH = "/progression/skills/skill[@name='skillGeneralPerks']"


def col(header, starts):
    for i, h in enumerate(header):
        if h.strip().lower().startswith(starts.lower()):
            return i
    sys.exit(f"column starting with '{starts}' not found in {header}")


def num(s, what):
    s = s.strip()
    try:
        v = float(s)
    except ValueError:
        sys.exit(f"bad number for {what}: '{s}'")
    if v != int(v):
        sys.exit(f"{what} must be a whole number, got {s}")
    return int(v)


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    table, vanilla, out = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3])

    rows = list(csv.reader(table.open(encoding="utf-8")))
    header, rows = rows[0], rows[1:]
    c_perk = col(header, "Governing perk")
    c_b = col(header, "b (")
    c_a = col(header, "a (")
    c_mod = col(header, "mod id")
    c_ing = col(header, "ingredient id")

    mods = OrderedDict()  # mod id -> {"perks": [...], "ings": [(ing, b, a)]}
    for r in rows:
        if not any(x.strip() for x in r):
            continue
        mod = r[c_mod].strip()
        m = mods.setdefault(mod, {"perks": None, "ings": []})
        if r[c_perk].strip():
            names = [p.strip() for p in r[c_perk].split(",") if p.strip()]
            unknown = [p for p in names if p not in PERK_IDS]
            if unknown:
                sys.exit(f"{mod}: unknown perk name(s) {unknown}; add them to PERK_IDS")
            m["perks"] = [PERK_IDS[p] for p in names]
        m["ings"].append((r[c_ing].strip(), num(r[c_b], f"{mod} b"), num(r[c_a], f"{mod} a")))

    # Check against vanilla recipes so a game update that changes a recipe is noticed.
    # Several recipes can share a name (forge-units and scrap variants); ingredients tell them apart.
    recipes = OrderedDict()
    for r in ET.parse(vanilla / "recipes.xml").getroot().iter("recipe"):
        recipes.setdefault(r.get("name"), []).append(r)
    problems = []
    sets = []        # (mod, ingredient, new count): b differs from the listed vanilla count
    conflicts = []   # recipe names whose vanilla tier/cost effects get removed
    for mod, m in mods.items():
        if not m["perks"]:
            problems.append(f"{mod}: no governing perk")
        variants = recipes.get(mod)
        if not variants:
            problems.append(f"{mod}: no vanilla recipe")
            continue
        has_conflicts = any(vanilla_conflicts(r) for r in variants)
        if has_conflicts:
            conflicts.append(mod)
            for r in variants:
                for g in r.findall("effect_group"):
                    if len(g) != len([pe for pe in g if pe in vanilla_conflicts(r)]):
                        problems.append(f"{mod}: vanilla effect_group has other effects; removing it would lose them")
        for ing, b, a in m["ings"]:
            hits = [(r, int(i.get("count", "1"))) for r in variants for i in r.findall("ingredient") if i.get("name") == ing]
            if not hits:
                problems.append(f"{mod}: ingredient {ing} not in vanilla recipe")
                continue
            for r, count in hits:
                real = int(count * (1 + tier1_perc(r, ing)))  # the game truncates ingredient counts
                if b == real:
                    if b != count:
                        sets.append((mod, ing, b))
                else:
                    problems.append(f"{mod}: {ing} vanilla count {count} (really charged: {real}) != table b {b}")
    # Some perks carry CraftingTier base_set (= the perk's own level) for recipes tagged with the perk.
    # That runs after our steps and overwrites them (v1.1.0 bug: grill, pot and anvil stopped at Q5).
    # Drop the tag from our recipes; the perk's CraftingTime bonus is kept by naming the recipes there.
    tag_removals = OrderedDict()  # tag -> [mod ids]
    time_bonuses = []             # (perk id, CraftingTime tags attribute, [mod ids])
    perk_defs = ET.parse(vanilla / "progression.xml").getroot().findall("perks/perk")
    tier_tags = {t for pk in perk_defs for pe in pk.findall("effect_group/passive_effect")
                 if pe.get("name") == "CraftingTier" and pe.get("operation") == "base_set"
                 for t in pe.get("tags", "").split(",") if t}
    for mod in mods:
        used = {t.strip() for r in recipes.get(mod, []) for t in r.get("tags", "").split(",")}
        for tag in sorted(used & tier_tags):
            tag_removals.setdefault(tag, []).append(mod)
    for tag, modlist in tag_removals.items():
        for pk in perk_defs:
            for pe in pk.findall("effect_group/passive_effect"):
                if tag not in pe.get("tags", "").split(",") or pe.get("name") == "CraftingTier":
                    continue
                if pe.get("name") == "CraftingTime":
                    time_bonuses.append((pk.get("name"), pe.get("tags"), modlist))
                else:
                    problems.append(f"{modlist}: removing tag {tag} would lose {pk.get('name')}'s {pe.get('name')}")
    if problems:
        sys.exit("Table does not match vanilla:\n  " + "\n  ".join(problems))

    # ---- progression.xml: CraftingTier per perk set ----
    groups = OrderedDict()  # tuple(perks) -> [mod ids]
    for mod, m in mods.items():
        groups.setdefault(tuple(m["perks"]), []).append(mod)

    p = ['<configs>',
         '\t<!-- Make Crafting Relevant Again: crafted item-mod quality follows the governing perk.',
         '\t     Generated by tools/gen_modquality.py from MOD_PERK_TABLE_Modified.ods. Do not hand-edit.',
         '\t     Quality = 1 + highest level among the listed perks (perk 0 = Q1 ... perk 5 = Q6).',
         '\t     Exception: Master Chef (3 levels, 1/2/3 skill points) = Q2/Q4/Q6 (see PERK_QUALITY).',
         '\t     Each step adds +1 when ANY listed perk reaches that level, so perks never add up.',
         '\t     ONE passive per effect_group on purpose: evaluating a ProgressionLevel requirement can',
         '\t     overwrite the player\'s shared MinEventContext.Tags (nested PerkLevel/AttributeLevel lookup',
         '\t     when a buff or item changes attribute/perk levels). The game re-applies the tags only per',
         '\t     effect_group, so later passives in a shared group would fail their tag check (v1.0.0 bug:',
         '\t     selector showed Q2 instead of Q6 and Craft was refused). -->',
         f'\t<append xpath="{HOST_XPATH}">']
    for perks, modlist in groups.items():
        tags = ",".join(modlist)
        qmaps = {tuple(PERK_QUALITY.get(pk, DEFAULT_QUALITY)) for pk in perks}
        if len(qmaps) != 1:
            sys.exit(f"{modlist}: governing perks {perks} have different quality maps; can't combine them")
        qmap = list(qmaps.pop())
        p.append(f'\t\t<!-- {", ".join(perks)}: perk level 0..{len(qmap) - 1} = Q{"/Q".join(map(str, qmap))} -->')
        for k in range(1, len(qmap)):
            step = qmap[k] - qmap[k - 1]
            if step <= 0:
                continue
            reqs = "".join(
                f'<requirement name="ProgressionLevel" progression_name="{pk}" operation="GTE" value="{k}"/>'
                for pk in perks)
            p.append(f'\t\t<effect_group name="MCRA mod quality step {k}: {modlist[0]}"><passive_effect name="CraftingTier" operation="base_add" value="{step}" '
                     f'tags="{tags}" compare_type="or">{reqs}</passive_effect></effect_group>')
    p.append('\t</append>')
    if time_bonuses:
        p.append('\t<!-- recipes.xml removes the perk tag from these recipes; keep the perk\'s crafting speed bonus. -->')
    for perk, tags, modlist in time_bonuses:
        p.append(f'\t<csv xpath="/progression/perks/perk[@name=\'{perk}\']/effect_group/passive_effect'
                 f'[@name=\'CraftingTime\' and @tags=\'{tags}\']/@tags" op="add">{",".join(modlist)}</csv>')
    p += ['</configs>', '']

    # ---- recipes.xml: cost scaling ----
    r = ['<configs>',
         '\t<!-- Make Crafting Relevant Again: ingredient cost = b + a*(quality-1).',
         '\t     b = vanilla Q1 amount, a from MOD_PERK_TABLE_Modified.ods. Generated; do not hand-edit. -->']
    if conflicts or sets:
        r.append('\t<!-- Workstation tools: drop vanilla\'s "always quality 1" (CraftingTier base_set) and its old')
        r.append('\t     +25% cost modifier; b (what vanilla really charged) becomes the base count instead. -->')
    for mod in conflicts:
        r.append(f'\t<remove xpath="/recipes/recipe[@name=\'{mod}\']/effect_group"/>')
    if tag_removals:
        r.append('\t<!-- The perk behind this tag sets CraftingTier to its own level (max 5), overwriting our steps. -->')
    for tag, modlist in tag_removals.items():
        for mod in modlist:
            r.append(f'\t<csv xpath="/recipes/recipe[@name=\'{mod}\']/@tags" op="remove">{tag}</csv>')
    for mod, ing, b in sets:
        r.append(f'\t<set xpath="/recipes/recipe[@name=\'{mod}\']/ingredient[@name=\'{ing}\']/@count">{b}</set>')
    for mod, m in mods.items():
        effs = [(ing, a) for ing, b, a in m["ings"] if a > 0]
        if not effs:
            continue
        r.append(f'\t<append xpath="/recipes/recipe[@name=\'{mod}\']">')
        r.append('\t\t<effect_group>')
        for ing, a in effs:
            r.append(f'\t\t\t<passive_effect name="CraftingIngredientCount" level="2,6" operation="base_add" '
                     f'value="{a},{5 * a}" tags="{ing}"/>')
        r.append('\t\t</effect_group>')
        r.append('\t</append>')
    r += ['</configs>', '']

    cfg = out / "Config"
    cfg.mkdir(parents=True, exist_ok=True)
    (cfg / "progression.xml").write_text("\n".join(p), encoding="utf-8")
    (cfg / "recipes.xml").write_text("\n".join(r), encoding="utf-8")
    for f in ("progression.xml", "recipes.xml"):
        ET.parse(cfg / f)  # well-formed check
    print(f"{len(mods)} mods, {len(groups)} perk sets, "
          f"{sum(1 for m in mods.values() for i in m['ings'] if i[2] > 0)} scaled ingredients -> {cfg}")


if __name__ == "__main__":
    main()
