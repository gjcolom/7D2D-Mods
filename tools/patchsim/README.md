# patchsim: offline 7DTD XML patch-chain simulator

Applies the vanilla config plus each mod's `Config/` XPath patches, in the order given, the way the game does it (`System.Xml.Linq` + `XPathEvaluate`).

- Prints `NO MATCH` for any op that matches nothing (the game logs these as `WRN XML patch ... did not apply`).
- Prints match counts for any mod folder whose name contains `zPatch`.
- Writes the merged XML to `<outDir>`.

## Build and run

```bash
cd tools/patchsim && dotnet build -c Release && rm -rf obj
dotnet bin/Release/net8.0/patchsim.dll "<game>/Data/Config" /tmp/out loot.xml,items.xml "<game>/Mods/A/Config/" "<game>/Mods/B/Config/" ...
```

- List the mod `Config/` dirs in the game's load order. The order is in the log: `Trying to load from folder`.
- Check the merged loot.xml for groups referenced before they are defined. The game throws on that; it is not caught as a patch warning.
- Supported ops: `append`, `prepend`, `insertAfter`, `insertBefore`, `remove`, `set`, `setattribute`, `removeattribute`, `csv`. `conditional` and `include` are not supported.
