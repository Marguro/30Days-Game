# Pop-up book transition

Plays on every change of place: **shop ↔ town** (opening and closing the map) and **town ↔ town shop**. Menus and buttons never fold; they fade out while the scene folds and back in when it has settled.

(A first version turned the whole screen like a page. The project owner asked for the scene itself to fold instead, and it was removed.)

## What happens
1. The UI fades out and ignores clicks.
2. The things in the old place fold flat on their own bottom edge, front ones first. A paper page is behind them.
3. The place is changed.
4. The things of the new place stand up, back ones first, going a little past upright.
5. The UI fades in, with a few sparkles.

## Which things fold (`PopUpBook` in the scene)
| Place | Pieces |
|---|---|
| Shop | `ShopBg`, `Player`, `Leader`, `Table`; each shelf under `Shelves/Units`; each customer under `Shop Floor` |
| Town | `Sky`, `Hills`, `Ground`, `Fountain`, the two trees and each house under `Houses` |
| Town shop | `Background`, `Awning`, `Character`, `Counter`, `Goods` of `Stall Scene` |

**New things in the town:** drag them into `Town > Pieces` of the `PopUpBook` object, or they will not fold. Each piece folds around the bottom of its picture.

## Safety
- Only position and size are changed, and both are put back exactly. A character who walks meanwhile keeps walking.
- A hitch while loading cannot skip the animation (each frame advances at most 1/30 s).
- Going to the menu or loading a save drops the pending change and restores everything.
- With the switch off, the change is instant.

For a new place: add a `PopUpSet` and a method like `EnterStall` in `PopUpBook`.

## The town (added after milestone 5)
Opening the map now shows a town behind the vendor buttons (`Town Scene` in the scene, script `TownScene`): sky, hills with a castle, ground, a house per vendor, a fountain and trees. The shop's own buttons are hidden there; the top bar stays.

Shop ↔ town folds too (the project owner asked for it). New art in the player's shop must be added to `Shop > Pieces` of `PopUpBook`.

**Real art:** drag pictures into the "Pictures" fields of `TownScene`; a vendor's own building goes into `Map Building Sprite` of its vendor asset. Placeholders are in `Assets/Sprites/Placeholder/Town`. Without one, a vendor gets a house with a roof in its awning colour, placed from its map position, so a new vendor appears by itself.
