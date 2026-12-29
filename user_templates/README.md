# User templates

Put your own Realism item templates (patches) in this folder. Any subfolders and file names work; only `.json` files are read. Updates to the mod never add, change or delete anything here.

## Load order

1. The mod's own templates (`../templates`) load first.
2. Then this folder: depth-first, and within each folder files and subfolders in alphabetical order.

For each item, the **last** entry loaded wins.

## Full entries and field overrides

**Full entry** (the default). It replaces every earlier entry for the item. Fields it leaves out do **not** keep earlier values: vanilla stats stay at the game's value, and Realism stats go to their default.

**Field override.** Add `"$override": true` to change only the fields you list and keep everything else from the earlier entries, including the mod's own template:

```json
{
    "5447a9cd4bdc2dbd208b4567": {
        "$type": "RealismMod.Gun, RealismMod",
        "$override": true,
        "ItemID": "5447a9cd4bdc2dbd208b4567",
        "WeaponAllowADS": true
    }
}
```

Several overrides for the same item stack in load order. An override can't reset a field to its default; use a full entry for that.

## Reskins

Set `"TemplateID": "<base item id>"` to give an item the stats of another item's template. Fields you set on the reskin itself win over the inherited ones. The base can be in any file, in any order.

## Checking what happened

The server log has warnings for unknown keys, bad values, duplicate ids and missing reskin bases. For a summary and per-item details, set `logLevel` to `Debug` in the server's `sptLogger.json`.
