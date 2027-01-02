# Izzy Mini

Nine weapons from Izayo's newer pack ([Nexus 12005](https://www.nexusmods.com/7daystodie/mods/12005), v1.1.0.4), made to
work next to the older `7D1.0_*` Izzy packs. Personal use. All weapons, models and sounds are Izayo's work.

Two mod folders, both needed:

| Folder | What it is | Where it lives |
|---|---|---|
| `7D3.0_IzzyMini_Assets` | Everything by Izayo: models, sounds, icons, settings (1.1 GB) | **Not in this repo.** Made by `tools/extract.py` from the download |
| `ZZ_NewIzzyGuns` | Only our own work: loot, traders, fixes, a small DLL | Here |

Normally only `ZZ_NewIzzyGuns` changes, so that is the only folder to copy again after an update.

**Weapons:** AR-57, VP70, FN-57, SKS, M1014, G36C, M1919 Stinger, Walther, Rocket Flail. Planned: M2 Browning with .50 ammo.

## What the patch folder does
- **Loot and traders:** every weapon gets its own entry in its tier. Traders use the odds and stage of the M134 minigun.
- **Animations:** the older `0-7D2.5_Izayo_WeaponFixes` only keeps the animations of older Izzy guns. The DLL does it for these.
- **Bright magenta muzzle brakes and chokes:** the models have an empty material slot there. The DLL fills it.
- **Hands:** the vanilla hands no longer come back while another Izzy gun is held.
- **SKS:** aiming is no longer blocked after each shot.
- **Walther:** the reflex sight and the 2x and 4x scopes line up when aiming.
- **Stinger:** accepts the sawed-off barrel, and the older magazine mods no longer add a second ammo box. It cannot aim;
  Izayo has not built that.
- **M1014:** the tube extender adds shells again.
- **T4 weapons** use the Advanced Repair Kit.
- **Attachments:** each gun only takes mods its model has a part for (magazine and trigger mods excepted). The SKS takes no
  foregrip, and the Stinger takes no sights, because it cannot aim.
- The older Reflex Sight A and B do not fit these guns, because they would be invisible. The normal one does.

## Building
```
python tools/extract.py <folder with the download> [--assets]
dotnet build ZZ_NewIzzyGuns/Source -c Release -p:GamePath="<game folder>"
python tools/check.py <game folder> <assets mod folder> <patch mod folder> [--bundles]
```
`--assets` also copies the models, needed only the first time. `check.py` applies vanilla plus every installed mod in load
order and reports anything missing or duplicated, without starting the game. It needs `lxml`, and `UnityPy` for `--bundles`.
