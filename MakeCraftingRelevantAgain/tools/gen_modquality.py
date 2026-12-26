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
    Legendary parts at Q6               (optional; only on the first row of each mod; blank = 0)

Rules (see DESIGN.md, part 1):
  * Crafted quality = 1 + highest level among the mod's governing perks (perk 0 = Q1 ... perk 5 = Q6).
    For each step k = 1..5 there is one CraftingTier +1 effect that applies when ANY of the
    governing perks is at level k or higher, so several perks never add up.
  * Magazine-governed rows (SKILL_IDS, e.g. "Workstations magazines") instead follow a crafting skill,
    like vanilla guns: Q1 at the level where vanilla unlocks the recipe (if vanilla never locks it, the
    recipe is made learnable and unlocks at skill level 1), Q6 at the skill's max_level, Q2..Q5 evenly
    spaced in between. User rule 2026-12-26 (v1.2.0) for the anvil, bellows, grill and pot.
  * Workstation tools (grill, pot, anvil, bellows) are rows too. Vanilla forces their recipes to tier 1
    (CraftingTier base_set) and adds an old +25% cost; both are removed and b = what vanilla really
    charged, written as the recipe's base count.
  * Legendary parts (user rule 2026-12-26): Q6 also costs N legendary parts (column, normally 1),
    vanilla's own Q6 pattern for guns/armor/tools (ingredient count 0, +N at crafting tier 6).
    Forge recipes can't take them (the forge only takes smelted materials), so they must be 0.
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
}

# Magazine (crafting skill) governors. A row names exactly one of these and no perks.
SKILL_IDS = {
    "Workstations magazines": "craftingWorkstations",
    "Food magazines": "craftingFood",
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

def vanilla_names(vanilla):
    """English display names of items, from vanilla Localization.csv."""
    out = {}
    with (vanilla / "Localization.csv").open(encoding="utf-8") as f:
        rd = csv.reader(f)
        hdr = next(rd)
        ki, ei = hdr.index("Key"), hdr.index("english")
        for row in rd:
            if len(row) > ei:
                out[row[ki]] = row[ei]
    return out


LP = "resourceLegendaryParts"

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
    c_lp = next((i for i, h in enumerate(header) if h.strip().lower().startswith("legendary parts")), None)

    mods = OrderedDict()  # mod id -> {"perks": [...], "ings": [(ing, b, a)], "lp": legendary parts at Q6}
    for r in rows:
        if not any(x.strip() for x in r):
            continue
        mod = r[c_mod].strip()
        m = mods.setdefault(mod, {"perks": None, "ings": [], "lp": 0})
        if c_lp is not None and len(r) > c_lp and r[c_lp].strip():
            m["lp"] = num(r[c_lp], f"{mod} legendary parts")
        if r[c_perk].strip():
            names = [p.strip() for p in r[c_perk].split(",") if p.strip()]
            skills = [p for p in names if p in SKILL_IDS]
            unknown = [p for p in names if p not in PERK_IDS and p not in SKILL_IDS]
            if unknown:
                sys.exit(f"{mod}: unknown perk name(s) {unknown}; add them to PERK_IDS or SKILL_IDS")
            if skills and len(names) != 1:
                sys.exit(f"{mod}: a magazine governor can't be combined with anything else: {names}")
            m["skill"] = SKILL_IDS[skills[0]] if skills else None
            m["perks"] = [] if skills else [PERK_IDS[p] for p in names]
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
        if not m["perks"] and not m.get("skill"):
            problems.append(f"{mod}: no governing perk")
        variants = recipes.get(mod)
        if not variants:
            problems.append(f"{mod}: no vanilla recipe")
            continue
        if m["lp"] > 0:
            if any(r.get("craft_area") == "forge" for r in variants):
                problems.append(f"{mod}: forge recipes can't take legendary parts; set its column to 0")
            if any(i.get("name") == LP for r in variants for i in r.findall("ingredient")):
                problems.append(f"{mod}: vanilla recipe already uses legendary parts")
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
    # Magazine-governed recipes: Q1 at vanilla's unlock level (or 1 if vanilla never locks the recipe),
    # Q6 at the skill's max level, steps evenly spaced. Same CraftingTier pattern as vanilla guns.
    skill_defs = {cs.get("name"): cs for cs in
                  ET.parse(vanilla / "progression.xml").getroot().findall("crafting_skills/crafting_skill")}
    skill_steps = OrderedDict()   # skill -> OrderedDict(tuple(levels) -> [mod ids])
    new_unlocks = OrderedDict()   # skill -> [mod ids] that vanilla never locked (made learnable, unlock at 1)
    for mod, m in mods.items():
        sk = m.get("skill")
        if not sk:
            continue
        cs = skill_defs.get(sk)
        if cs is None:
            problems.append(f"{mod}: crafting skill {sk} not in vanilla")
            continue
        top = int(cs.get("max_level"))
        starts = [int(pe.get("level").split(",")[0]) for pe in cs.findall("effect_group/passive_effect")
                  if pe.get("name") == "RecipeTagUnlocked" and mod in pe.get("tags", "").split(",")]
        if any(pe.get("name") == "CraftingTier" and mod in pe.get("tags", "").split(",")
               for c in skill_defs.values() for pe in c.findall("effect_group/passive_effect")):
            problems.append(f"{mod}: vanilla already has a CraftingTier for it in a crafting skill")
        learnable = any("learnable" in r.get("tags", "").split(",") for r in recipes.get(mod, []))
        if starts:
            start = min(starts)
            if not learnable:
                problems.append(f"{mod}: unlocked by {sk} but its recipe isn't learnable")
        else:
            if learnable:
                problems.append(f"{mod}: learnable but {sk} doesn't unlock it (another skill or a schematic?)")
            start = 1
            new_unlocks.setdefault(sk, []).append(mod)
        m["unlock_row"] = next((de for de in cs.findall("display_entry")
                                if any(mod in ue.get("item", "").split(",") for ue in de.findall("unlock_entry"))), None)
        levels = tuple(int(start + k * (top - start) / 5 + 0.5) for k in range(1, 6))
        if len(set(levels)) != 5 or levels[0] <= start:
            problems.append(f"{mod}: {sk} range {start}..{top} too small for 5 steps")
        m["skill_levels"] = (start,) + levels
        skill_steps.setdefault(sk, OrderedDict()).setdefault(levels, []).append(mod)
    if problems:
        sys.exit("Table does not match vanilla:\n  " + "\n  ".join(problems))

    # ---- progression.xml: CraftingTier per perk set ----
    groups = OrderedDict()  # tuple(perks) -> [mod ids]
    for mod, m in mods.items():
        if m["perks"]:
            groups.setdefault(tuple(m["perks"]), []).append(mod)

    p = ['<configs>',
         '\t<!-- Make Crafting Relevant Again: crafted item-mod quality follows the governing perk.',
         '\t     Generated by tools/gen_modquality.py from MOD_PERK_TABLE_Modified.ods. Do not hand-edit.',
         '\t     Quality = 1 + highest level among the listed perks (perk 0 = Q1 ... perk 5 = Q6).',
         '\t     Each step adds +1 when ANY listed perk reaches that level, so perks never add up.',
         '\t     ONE passive per effect_group on purpose: evaluating a ProgressionLevel requirement can',
         '\t     overwrite the player\'s shared MinEventContext.Tags (nested PerkLevel/AttributeLevel lookup',
         '\t     when a buff or item changes attribute/perk levels). The game re-applies the tags only per',
         '\t     effect_group, so later passives in a shared group would fail their tag check (v1.0.0 bug:',
         '\t     selector showed Q2 instead of Q6 and Craft was refused). -->',
         f'\t<append xpath="{HOST_XPATH}">']
    for perks, modlist in groups.items():
        tags = ",".join(modlist)
        p.append(f'\t\t<!-- {", ".join(perks)}: perk level 0..5 = Q1/Q2/Q3/Q4/Q5/Q6 -->')
        for k in range(1, 6):
            step = 1
            reqs = "".join(
                f'<requirement name="ProgressionLevel" progression_name="{pk}" operation="GTE" value="{k}"/>'
                for pk in perks)
            p.append(f'\t\t<effect_group name="MCRA mod quality step {k}: {modlist[0]}"><passive_effect name="CraftingTier" operation="base_add" value="{step}" '
                     f'tags="{tags}" compare_type="or">{reqs}</passive_effect></effect_group>')
    p.append('\t</append>')
    for sk, steps in skill_steps.items():
        p.append(f'\t<!-- Magazine-governed: Q1 at the unlock level, Q6 at {sk} max, evenly spaced (vanilla gun pattern;')
        p.append('\t     the game truncates the interpolated value, so each step lands exactly at its level). -->')
        p.append(f'\t<append xpath="/progression/crafting_skills/crafting_skill[@name=\'{sk}\']">')
        p.append(f'\t\t<effect_group name="MCRA tool quality: {sk}">')
        if sk in new_unlocks:
            p.append(f'\t\t\t<passive_effect name="RecipeTagUnlocked" operation="base_set" level="1,{skill_defs[sk].get("max_level")}" '
                     f'value="1" tags="{",".join(new_unlocks[sk])}"/>')
        for levels, modlist in steps.items():
            p.append(f'\t\t\t<passive_effect name="CraftingTier" operation="base_add" level="{",".join(map(str, levels))}" '
                     f'value="1,2,3,4,5" tags="{",".join(modlist)}"/>')
        p.append('\t\t</effect_group>')
        p.append('\t</append>')
    # Skill-page rows showing each tool's quality steps (like vanilla gun rows). Tools sharing a skill and
    # levels share one row. Placed after the vanilla row that unlocks the tool, else at the end.
    names = vanilla_names(vanilla)
    loc = []
    if skill_steps:
        p.append('\t<!-- Skill-page rows showing the tools\' quality steps (like vanilla gun rows). Workstations has more rows')
        p.append('\t     than fit on one page; Config/XUi_InGame/windows.xml (bundled Skill Unlock Pager, not generated) shows the page buttons. -->')
    for sk, steps in skill_steps.items():
        for levels, modlist in steps.items():
            start = mods[modlist[0]]["skill_levels"][0]
            ul = ",".join(map(str, (start,) + levels))
            if len(modlist) == 1:
                entry = f'<display_entry item="{modlist[0]}" unlock_level="{ul}"/>'
            else:
                key = "mcraRow_" + "_".join(modlist)
                loc.append((key, " & ".join(names[x] for x in modlist[:-1]) + " & " + names[modlist[-1]].split(" ")[-1]
                            if all(names[x].split(" ")[:-1] == names[modlist[0]].split(" ")[:-1] for x in modlist)
                            else " & ".join(names[x] for x in modlist)))
                entry = (f'<display_entry icon="{modlist[0]}" name_key="{key}" has_quality="true" unlock_level="{ul}">'
                         f'<unlock_entry item="{",".join(modlist)}" unlock_tier="1"/></display_entry>')
            row = mods[modlist[0]]["unlock_row"]
            if row is not None and all(mods[x]["unlock_row"] is row for x in modlist):
                first = row.find("unlock_entry").get("item").split(",")[0]
                p.append(f'\t<insertAfter xpath="/progression/crafting_skills/crafting_skill[@name=\'{sk}\']'
                         f'/display_entry[unlock_entry[@item=\'{first}\']]">{entry}</insertAfter>')
            else:
                p.append(f'\t<append xpath="/progression/crafting_skills/crafting_skill[@name=\'{sk}\']">{entry}</append>')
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
    if new_unlocks:
        r.append('\t<!-- Vanilla never locked these; they now unlock with their magazine skill (level 1 = Q1). -->')
    for sk, modlist in new_unlocks.items():
        for mod in modlist:
            r.append(f'\t<csv xpath="/recipes/recipe[@name=\'{mod}\']/@tags" op="add">learnable</csv>')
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
    lp_mods = [(mod, m["lp"]) for mod, m in mods.items() if m["lp"] > 0]
    if lp_mods:
        r.append('\t<!-- ===== Legendary parts at Q6 (delete this whole section to turn it off) =====')
        r.append('\t     Same pattern vanilla uses for Q6 guns, armor and tools: listed with count 0, +N only at Q6.')
        r.append('\t     Forge recipes are excluded (the forge only takes smelted materials). -->')
        for mod, n in lp_mods:
            r.append(f'\t<append xpath="/recipes/recipe[@name=\'{mod}\']"><ingredient name="{LP}" count="0"/>'
                     f'<effect_group><passive_effect name="CraftingIngredientCount" level="6" operation="base_add" '
                     f'value="{n}" tags="{LP}"/></effect_group></append>')
        r.append('\t<!-- ===== end of legendary parts section ===== -->')
    r += ['</configs>', '']

    cfg = out / "Config"
    cfg.mkdir(parents=True, exist_ok=True)
    (cfg / "progression.xml").write_text("\n".join(p), encoding="utf-8")
    (cfg / "recipes.xml").write_text("\n".join(r), encoding="utf-8")
    lp = cfg / "Localization.csv"
    if loc:
        lp.write_text("Key,File,Type,UsedInMainMenu,NoTranslate,english\n"
                      + "".join(f'{k},progression,Skill,,,"{v}"\n' for k, v in loc), encoding="utf-8")
    elif lp.exists():
        lp.unlink()
    for f in ("progression.xml", "recipes.xml"):
        ET.parse(cfg / f)  # well-formed check
    for mod, m in mods.items():
        if m.get("skill"):
            print(f"  {mod}: {m['skill']} levels Q1..Q6 = {m['skill_levels']}")
    print(f"{len(lp_mods)} recipes need legendary parts at Q6")
    print(f"{len(mods)} mods, {len(groups)} perk sets, {sum(len(v) for v in skill_steps.values())} magazine level sets, "
          f"{sum(1 for m in mods.values() for i in m['ings'] if i[2] > 0)} scaled ingredients -> {cfg}")


if __name__ == "__main__":
    main()
