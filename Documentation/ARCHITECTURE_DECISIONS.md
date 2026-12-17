# Architecture Decisions

Status values: **Proposed**, **Accepted**, **Replaced**.

## ADR-001 Reuse `mini-game` ScriptableObject state
- **Status:** Replaced by ADR-005 (the owner chose not to merge that branch).

## ADR-002 Two Managers only: GameManager and SaveManager
- **Status:** Accepted
- **Decision:** `GameManager` coordinates the lifecycle; `SaveManager` coordinates persistence (a plain class, owned by `GameManager`). Gameplay rules live in small classes inside `GameSession`.
- **Consequences:** no giant coordinator; a further Manager only when a system needs per-frame coordination.

## ADR-003 DayCycle is the only writer of day and phase
- **Status:** Accepted
- **Decision:** forward-only `TryCompletePhase(expected)`; phase-limited activities are data, checked in `GameSession`.
- **Consequences:** phases cannot be skipped. A short press cooldown in `GameManager` stops double presses.

## ADR-004 Versioned, sectioned JSON save
- **Status:** Accepted
- **Decision:** one run file (`RunState` with a section per system) and a separate records file. No PlayerPrefs.
- **Consequences:** new data is a new field; field names are part of the format.

## ADR-005 Run data is one plain C# object, not assets
- **Status:** Accepted (2026-12-14, work in `day-cycle` only)
- **Context:** no merge of `mini-game`; assets would keep values between runs in a build.
- **Decision:** `RunState` holds the run; New Game creates a new one. `GameConfig` holds only settings.
- **Consequences:** reset and load are simple and testable. `mini-game` duplicates energy, money, kitchen and inventory and must be adapted when merged.

## ADR-006 Game code in its own assemblies
- **Status:** Accepted
- **Decision:** `ThirtyDays.Game`, `.Editor`, `.Tests.EditMode`, `.Tests.PlayMode`, scoped to the new folders.
- **Consequences:** testable; code in these assemblies cannot reference scripts that have no assembly definition.

## ADR-007 Day 1 starts at Delivery
- **Status:** Accepted
- **Decision:** every day has the same five phases; the prototype starts day 1 at preparation. Change `GameConfig.startPhase` to switch.

## ADR-008 Best record ranking
- **Status:** Accepted
- **Decision:** win over loss, then score (grade formula), then days.

## ADR-009 The shop is scene objects; views only read the run
- **Status:** Accepted (KAN-47)
- **Context:** the shop (background, player, counter, shelves, visitors) must be separate from the UI.
- **Decision:** the shop is sprites under `=== ENVIRONMENT ===`. `ShelvesView` extends `ScreenView` and only reads `RunState`; `CustomerWalker` only moves. Rules for stocking, upgrading and selling go in `Core` (KAN-56, KAN-55) and the views redraw from `GameSession.Changed`.
- **Consequences:** art can be replaced in the scene without code changes. The run data (`inventory.shelf`, `shopLevel`) is unchanged, so saves are not affected.

## ADR-010 Products are assets; ShopSystem owns the shelf and shop level
- **Status:** Accepted (KAN-56)
- **Decision:** goods are `ProductDefinition` assets listed in `GameConfig.products`; the run only stores IDs and counts (`Stack`). `ShopSystem` is the single writer of `inventory.shelf` and `shopLevel`. Capacity, upgrade prices and allowed phases are `GameConfig` data. `GameConfig.maxShopLevel` was removed in favour of `shelfCapacity.Length`, so there is one source of truth.
- **Consequences:** a new product or a new shop level needs no code. A deleted product leaves its ID in old saves and is shown as 📦. Selling (KAN-55) takes prices from `ProductDefinition.sellPrice`. The Debug panel still writes `inventory.warehouse` directly until cooking exists.

## ADR-011 CustomerQueue runs the Opening phase; customers shop by themselves
- **Status:** Accepted (KAN-55). An earlier version, where the player served one customer at a time at the counter, was replaced by this on the owner's request.
- **Decision:** `CustomerQueue` (Core) lines up the customers when Opening starts and is driven by `Tick(seconds)`. Customers are in a stage (entering, browsing, leaving) with the time spent in it. They take goods from the shelf through `ShopSystem` and pay through `Economy`. The queue blocks closing the shop while anyone is coming or inside, and ends the phase when the last customer has left. `GameManager.Update` is the clock and can pause it (`ShopPaused`). The queue is saved in `RunState.shopDay` (additive, save version stays 1). `ShopFloor` only draws, from the saved stage and time.
- **Consequences:** several customers at once, pause, save/load and tests need no pictures. A day cannot be skipped through Opening, so tests that pass through it use a config with no customers. Customer art, more looks and animation can change without touching the rules.

## ADR-012 The town is a system plus assets; activities can have handlers
- **Status:** Accepted (KAN-57, KAN-58)
- **Decision:** `TownSystem` (Core) is the only writer of vendor relations and of what is bought at the stalls. Vendors, ingredients, inks and tomes are ScriptableObject assets listed in `GameConfig`, so a new stall or item needs no code. The town is open in the phases of the existing "town" activity (one source of truth). `GameManager.SetActivityHandler` lets a window say what an activity does; an activity without a handler still only pays its energy and shows the "not ready yet" message. The town map and stall are pop-up windows, as in the prototype; a walkable town scene (KAN-15) can replace them later without touching the rules.
- **Consequences:** `cook` and `write_scroll` can use the same handler later. Inks and tomes are bought here, but writing scrolls and studying tomes are other features that will read `inventory.ink`, `spellbook.ownedTomes` and `TownSystem.StateOf`.

## ADR-013 A stall's surroundings are world objects
The stall window used to draw its background, vendor and goods as UI images. They are now SpriteRenderers in one
shared `StallScene`, the same split as the shop, so art can be added as sprites per vendor. The UI stays on the
canvas and drives the scene (`Show`, `Hide`). Because an overlay canvas draws over the world, the shop's UI is
switched off while a stall is open. A `Stall` sorting layer keeps the scene in front of the shop.

## ADR-014 Save slots on the existing SaveManager
One autosave plus player slots, each a whole `RunState` in its own file, so one broken file costs one slot.
`SaveManager` and `GameManager` were extended; no new Manager. The autosave keeps the name `run.json`, so no migration.
Player slots survive game over (chosen by the project owner). Writes stay on the main thread: files are a few KB.
Loading makes a new `GameSession`; windows close through `ScreenView.OnRunReplaced`. See `SAVE_SYSTEM.md`.

## ADR-015 The fight is data in the run, simulated in Core
- **Status:** Accepted (KAN-52)
- **Decision:** `BattleSystem` (Core, part of `GameSession`) holds every rule and works only on `RunState.battle`; there is no battle Manager. It advances in fixed steps of 0.05 s, so frame rate does not change the result. Spells, monsters and numbers are assets reached through `GameConfig.battle`. `BattleScene` (world) and `BattleView` (UI) only show it.
- **Consequences:** a fight can be saved and continued, and tested without a scene. The save version stays 1 (the new field is optional). Scrolls are the existing `ScrollSpell` data, so the drawing desk needs no change in the fight.

## ADR-016 Animation is a presentation layer of its own
- **Status:** Accepted (visual polish, milestone 1)
- **Decision:** small components in `Presentation/` with tuning in two assets; DOTween for movement; particles drawn by our own UI mesh; no new Manager. The player's switches are in PlayerPrefs, not in a save slot. Game rules never read them or wait for an animation. DOTween's assembly files were created so `ThirtyDays.Game` can reference it.
- **Consequences:** new effects need only an entry in `VfxConfig`. A new button needs `ButtonFeel` (the builder adds it).
