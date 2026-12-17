# Pop-up book transition

Plays when the player **goes into a town shop and when they come back**. Opening the town map only fades. Menus and buttons never fold; they fade out while the scene folds and back in when it has settled.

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
| Town shop | `Background`, `Awning`, `Character`, `Counter`, `Goods` of `Stall Scene` |

**New art in the shop:** drag it into `Shop > Pieces` of the `PopUpBook` object, or it will not fold. Each piece folds around the bottom of its picture, so one sprite per thing folds best. If `ShopBg` is split into wall, windows and pillars, they can fold one by one.

## Safety
- Only position and size are changed, and both are put back exactly. A character who walks meanwhile keeps walking.
- A hitch while loading cannot skip the animation (each frame advances at most 1/30 s).
- Going to the menu or loading a save drops the pending change and restores everything.
- With the switch off, the change is instant.

For a new place: add a `PopUpSet` and a method like `EnterStall` in `PopUpBook`.
