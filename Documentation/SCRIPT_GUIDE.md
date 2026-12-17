# Script Guide

How every script added on `day-cycle` works, where to change things, and which design patterns are used. About 2,500 lines including tests. Your teammate's `mini-game` scripts are not covered.

**Read these three first:** [Where do I change…?](#where-do-i-change) · [Traps](#traps) · [Design patterns](#design-patterns)

---

## The big picture

```mermaid
flowchart TD
  subgraph UI [UI: shows things and sends requests]
    V[HudView, PhaseActionView, ActivityPanelView, menus]
  end
  subgraph Flow
    GM[GameManager: menu, new game, continue, end]
  end
  subgraph Core [Core: the rules]
    GS[GameSession] --> DC[DayCycle]
    GS --> EC[Economy]
    GS --> EN[EnergySystem]
    DC --> RS[(RunState: all data of one run)]
    EC --> RS
    EN --> RS
  end
  SM[SaveManager -> SaveService -> files]
  V -- call --> GM
  GM --> GS
  GM --> SM
  Core -. events .-> GM
  GM -. events .-> V
```

- **Data** lives in `RunState`. It has no behaviour.
- **Rules** live in small plain C# classes that change `RunState`.
- **`GameManager`** is the only MonoBehaviour that controls the game. It connects rules, saving and UI.
- **Views** never change data themselves.
- **Settings** (numbers, phase texts, activities) live in `Assets/Data/Game/GameConfig.asset`.

---

## What happens when…

**Press Play.** `GameManager.Awake` creates the `SaveManager`. State is `MainMenu`. `MainMenuView` asks whether there is a save and what the best record is.

**New game.** `GameManager.NewGame` → deletes the old run file → `RunState.CreateNew(config)` → `new GameSession` → state `Playing` → saves.

**Press the big button.** `PhaseActionView` → `GameManager.AdvancePhase(phaseShown)` → ignored if pressed again within 0.4 s → `DayCycle.TryCompletePhase`:
1. Is it really the current phase? Is any "blocker" objecting?
2. `PhaseExited` → phase moves one step.
3. If Night just ended: day +1, energy refilled, `DayStarted`.
4. `PhaseEntered`. The views redraw and the game saves at the end of the frame.

**Press an activity (or key 1–3).** `GameManager.PerformActivity(id)` → `GameSession.TryPerform` → checks run is active, then phase, then energy → spends energy. If refused, a Thai message is shown.

**Save.** Anything that changes the run raises `GameSession.Changed`. `GameManager` autosaves shortly after (also on leaving and quit). The player also saves to slots. See [SAVE_SYSTEM.md](SAVE_SYSTEM.md).

**Continue and load.** `GameManager.LoadSlot` reads a slot (Continue is slot 0, `run.json`); if broken, the backup. Then a new `GameSession` wraps the loaded data. Energy is not refilled.

**Game over.** `Economy.ChangeReputation` reaches 0 → `ReputationDepleted` → `GameManager.EndRun` → locks the run, builds the `GameResult`, updates the best record, deletes the autosave (player slots stay), state `GameOver`.

---

## Scripts

All paths are under `Assets/Scripts/Game/`.

### Core

**`Core/DayPhase.cs`**
- `DayPhase` enum: Delivery, Preparation, Opening, EndOfDay, Night. The order here **is** the play order.
- `PhaseMask`: a set of phases, used to say "allowed in Preparation and Opening".
- `DayPhases.Next` and `Contains`: helpers.

**`Core/GameConfig.cs`** (ScriptableObject)
- Start money, reputation and phase; energy per kitchen level and upgrade prices; grade formula; button cooldown.
- `phases`: for each phase the HUD name, button label and the word used in "can't do this during …".
- `activities`: id, name, allowed phases, energy cost.

**`Core/RunState.cs`**
- Everything about one run, and therefore everything in the save.
- Day, phase, money, reputation, energy and levels are private to outside code; only the rule classes change them.
- Sections (`inventory`, `spellbook`, `records`, `vendors`, `party`, `battles`, `flags`) are saved already but **no system fills them yet**.
- `CreateNew(config)` builds a fresh run.

**`Core/DayCycle.cs`**
- `TryCompletePhase(expected, out reason)`: the only way to move forward. You say which phase you are ending, so a repeated call can't skip.
- `AddBlocker(func)`: stop a phase from ending. Return a reason to block, `null` to allow. Call `RemoveBlocker` when done.
- Events: `PhaseExited`, `PhaseEntered`, `DayStarted`.

**`Core/EnergySystem.cs`**
- `Current`, `Max` (calculated from kitchen level, never saved), `TrySpend`, `TryUpgradeKitchen`.
- `RefillForNewDay` is called only by `DayCycle`.

**`Core/Economy.cs`**
- `AddMoney`, `TrySpendMoney`, `ChangeReputation` (kept between 0 and 100, remembers the peak).
- `ReputationDepleted` fires once when it reaches 0.

**`Core/GameSession.cs`**
- Creates the three systems above around one `RunState`.
- `CanPerform` / `TryPerform`: **the one place** where phase and energy rules for activities are checked.
- `Changed`: something changed.

**`Core/GameResult.cs`**
- Calculates score and grade: `reputation + 3 × wins + min(money / 100, 50)`; S ≥170, A ≥130, B ≥90, else C.
- `IsBetterThan`: win beats loss, then score, then days.

### Flow

**`Flow/GameManager.cs`** (on the `GameManager` object in the scene)
- States: `MainMenu, Initializing, Loading, Playing, GameOver, Ending`. The `Allowed` table lists which change is legal.
- Public methods: `NewGame`, `ContinueGame`, `ReturnToMenu`, `AdvancePhase`, `PerformActivity`, `RequestEnding`, `Show(message)`.
- Events: `StateChanged`, `SessionChanged`, `Message`.
- `IEndingSink.RequestEnding(id)` is the hook for a future winning event.

### Save

**`Save/SaveService.cs`**
- Writes one file safely: temporary file first, then replace, keeping `.bak`. Errors are logged, never thrown.

**`Save/SaveManager.cs`**
- Files in `Application.persistentDataPath`: `run.json` (autosave), `slot1.json`… (player slots) and `records.json`. Details: [SAVE_SYSTEM.md](SAVE_SYSTEM.md).
- `LoadRun` answers `Ok, Recovered, Missing, Corrupted` or `Incompatible`.
- `IsValid` rejects impossible data; `Repair` pulls values back into range.
- `Version` and `Migrate`: use these if the meaning of saved data ever changes.

### UI

| Script | What it does |
|---|---|
| `UI/ScreenView.cs` | Base class. Listens for changes; shows or hides its `content`; calls `Draw` |
| `UI/HudView.cs` | Day, phase, energy, money, reputation, menu button |
| `UI/PhaseActionView.cs` | The main button and its label |
| `UI/ActivityPanelView.cs` | Creates one button per activity in `GameConfig`; keys 1–9 |
| `UI/MessageView.cs` | Short message for 2.4 s; cleared when the screen changes |
| `UI/MainMenuView.cs` | Continue, new game, best record |
| `UI/GameResultView.cs` | Result screen with two buttons |
| `UI/ResultText.cs` | Shared wording for results |
| `UI/DebugPanelView.cs` | F1 test buttons; removed in release builds |

### Editor, tests and assemblies

- `Editor/MainSceneBuilder.cs`: menu **Thirty Days ▸ Build Main Scene** generates `Main.unity`.
- `Assets/Tests/EditMode/CoreTests.cs`, `SaveTests.cs`: rules and saving, no scene.
- `Assets/Tests/PlayMode/MainSceneTests.cs`: plays `Main` through its buttons.
- `.asmdef` files split the code into `ThirtyDays.Game`, `.Editor` and two test assemblies. `AssemblyInfo.cs` lets the tests see internal members.
- Run tests in Unity: **Window ▸ General ▸ Test Runner**.

---

## Where do I change…?

| I want to change | Edit |
|---|---|
| Start money or reputation | `GameConfig.asset` |
| Energy per kitchen level, upgrade price | `GameConfig.asset` |
| Phase names, button labels | `GameConfig.asset` → `phases` |
| Start day 1 at Preparation | `GameConfig.asset` → `startPhase` |
| Add an activity | `GameConfig.asset` → `activities` (button appears by itself) |
| Grade limits | `GameConfig.asset` |
| Best record ranking | `GameResult.IsBetterThan` |
| HUD words ("วันที่", "พลังงาน") | `HudView.Draw` |
| Refusal messages | `GameSession.CanPerform` |
| Result screen words | `GameResultView.Draw`, `ResultText` |
| Load error messages | `GameManager.ContinueGame` |
| Colours, layout, menu button text | `Main.unity` in the editor (see Trap 2) |
| Message duration | `MessageView` on the `Message` object in the scene |
| Save a new value | add a field to a class in `RunState.cs` |

### Adding real gameplay (example: cooking)
```csharp
// In your cooking script, with a [SerializeField] GameManager game
public void StartCooking()
{
    if (!game.PerformActivity("cook"))   // checks phase and energy, shows the message
        return;

    // ... your cooking here; write results into game.Session.State.inventory
}
```
If you change `RunState` directly (for example the inventory), nothing is told about it, so no save is triggered. Energy spent in the same step does trigger one. For other changes, add a method to a system that raises `Changed`.

If your script listens to a session event, subscribe again on `game.SessionChanged`: new game and continue create a new session.

---

## Traps

1. **Changing defaults in `GameConfig.cs` does nothing to the game.** The saved values in `GameConfig.asset` win. Edit the asset.
2. **"Build Main Scene" overwrites your scene edits.** Once you design the UI by hand, don't run it again (you can delete the script).
3. **PlayMode tests find objects by name** (`UI/HUD/Content/Bar/Day`, …). Renaming or moving UI breaks them; update the paths in the test.
4. **Tests expect the default numbers** (6 energy, 150 money). If you change the asset, update the PlayMode tests.
5. **Renaming a saved field loses that data** in existing saves. Add new fields; keep old names.
6. **Adding a sixth phase** means changing the enum, `DayPhases.Count`, `PhaseMask`, the `phases` list and the tests. Add it at the end of the enum, or old saves point at the wrong phase.

---

## Design patterns

| Pattern | Where | Why |
|---|---|---|
| **Observer** (C# events) | `DayCycle`, `Economy`, `GameSession`, `GameManager` → views | rules don't need to know the UI |
| **State machine** | `GameManager.Allowed` table; phase cycle in `DayCycle` | illegal changes are impossible |
| **Model / View separation** | `RunState` + rules vs `UI/*` | change the look without touching rules. It is MVC-like, not strict MVC or MVP |
| **Manager** | `GameManager`, `SaveManager` | one clear coordinator per job |
| **Facade / composition** | `GameSession` builds and exposes the systems | one entry point to a run; composition instead of inheritance |
| **Data-driven ScriptableObject** | `GameConfig` | designers change numbers without code |
| **Template method** | `ScreenView` with `IsVisible` and `Draw` | every screen updates the same way |
| **Dependency injection** | constructors in Core; Inspector references in views | testable, no hidden global lookups |
| **Interface boundary** | `IEndingSink` | the event system can be added later |
| **Data transfer object** | `RunState`, `GameResult` | exactly what is written to disk |

**Deliberately not used:** Singleton (the scene holds the `GameManager` reference), object pooling (nothing is spawned often yet), command pattern, and one class per state (simple enums are enough here).

---

## Story events (`Events/`)

An event is an asset that says **when** to check, **what must be true** and **what happens**.

| Script | What it does |
|---|---|
| `Events/GameEvent.cs` | the asset: ID, conditions, timing, priority, repeat rules, effects |
| `Events/EventCondition.cs` | condition types, comparisons, AND / OR groups |
| `Events/EventRunner.cs` | notes changes, then in `LateUpdate` checks and runs due events |

**Flow:** something changes → the runner notes it → `GameManager.LateUpdate` calls `Process()` → matching events are sorted by priority, then ID → each records itself in `RunState.firedEvents`, sets flags, changes money and reputation, shows its message, and may end the run as won.

### Make an event
1. **Create ▸ Thirty Days ▸ Game Event**, give it a unique `id`.
2. Add at least one group with at least one condition. An event with none never fires.
3. Choose `timing`:
   - `DayStart`: checked when a new day begins (also day 1 of a new game).
   - `PhaseEntry`: checked when a phase begins. This is the default.
   - `ValueChanged`: checked right after money, reputation or energy changes. Use it for "as soon as money reaches 1000".
4. Add it to **GameConfig ▸ Events**. An event that is not in the list does nothing.

`Assets/Data/Events/EVT_001.asset` is a placeholder (day ≥ 2), **switched off**. Tick `enabled` to try it.

**AND / OR:** `day ≥ 10 AND (money ≥ 500 OR reputation ≥ 60)` = set match **All**, group 1 (day ≥ 10), group 2 match **Any** (money, reputation).

### Rules to know
- A non-repeatable event fires once per run. A repeatable one fires at most once per day.
- `lastDay` makes an event missable.
- Gameplay that must not be interrupted calls `game.Events.AddHold(() => isBusy)`. Get `game.Events` again after `SessionChanged`.
- Changing an event's `id` after release makes old saves forget it happened.
- To add a condition type: add it at the **end** of `ConditionType` and handle it in `Condition.Read`.
- To add an effect: add a field to `GameEvent` and apply it in `EventRunner.Fire`.

**Not built yet:** boss countdown, an event popup (messages use the short message box), battle-end timing, inspector validation.

## Countdown before an event
An event can start a countdown that the HUD shows under the top bar.

- On the event set **Countdown Days** (for example 7) and **Countdown Label** (for example `บอสจะมา`). The HUD reads `บอสจะมาในอีก 7 วัน`, then `บอสจะมาวันนี้`, then disappears.
- The day it starts is not counted: started on day 2 with 7, it ends on day 9.
- To make something happen on that day, make a second event with the condition **CountdownEnded** and `id` = the first event's ID, timing `DayStart`.
- A running countdown is not restarted if its event fires again.
- Saved in `RunState.countdowns`. Text is in `HudView.Countdowns`; the position is the `Countdown` object under `UI/HUD/Content` in `Main.unity`.

The boss fight itself is not built; the countdown only counts and can trigger another event.

---

## Shop scene (`Shop/`) — KAN-47, part of KAN-44

The shop you see is **objects in the scene** under `=== ENVIRONMENT ===`, separate from the UI canvas (`MainCanvas`, under `=== UI ===`). Art is from `Assets/Sprites/InProduction`.

```
=== ENVIRONMENT ===
  Bg/ShopBg                       background
  Character/Player                the player, stands still behind the counter
  Character/Leader                the party leader (placeholder: Customer.png)
  Character/Leader Entrance       where the leader appears, off screen LEFT
  Character/Leader Counter Spot   where the leader stops, on the rug
  Furniture/Table (+Star)         the counter, drawn over the player
  Furniture/Shelves/Units/Shelf 1..5
```

Drawing order uses the sorting layer `PlayableArea`: Player 0, Table 1, Star 2, Leader 3. Shelves are 0 and their item icons 1.

| Script | Does | Does not |
|---|---|---|
| `ShelvesView` | Shows the shelf units for the current shop level and what is on them. Redraws when the run changes (same base class as the UI views). | Change the shelf. |
| `ShelfUnit` | One shelf: a grid of item emoji (3 columns × 4 rows = 12 slots, like the prototype). `Visible From Level` says from which shop level it exists (1, 2, 2, 3, 3 = 1, 3, 5 shelves). | Know any rules. |
| `ShelfLayout` | Plain C#. Deals the items out one shelf at a time. Tested in EditMode. | Anything with scenes. |
| `CustomerWalker` | A visitor that walks in, stops in front of the counter, walks out. `WalkToCounter()`, `WalkOut()`, events `Arrived`, `Left`. Reused later for customers who buy (KAN-55). | Decide who visits or why. |
| `LeaderVisit` | The leader walks in when the **Delivery** phase starts and out when it ends. A run loaded during Delivery shows the leader already there. | What the leader says or takes. |

Placeholder look: every item is an emoji (the product's `icon`), until real item art exists.

**Change it:**

| I want to… | Edit |
|---|---|
| Move or add a shelf | Move a `Shelf N` object. A new one: copy a shelf, set `Visible From Level` and add it to the list on `Shelves`. |
| Change where items sit on a shelf | `ShelfUnit` → Item grid fields |
| Change where the leader stands or enters | Move `Leader Counter Spot` or `Leader Entrance` |
| Change walking speed | `Leader` → `CustomerWalker` speeds (units per second) |
| Use a picture instead of an emoji for a product | Drag a sprite into the product asset's `Icon Sprite`. Empty = the emoji is used |

**Debug button (F1 panel):** "ของเข้าคลัง +2" puts 2 of the next product in the warehouse, as cooking will later. See the shelf section below.

**Trap:** `=== UI ===` is switched off in `Main.unity` right now, so the whole canvas is hidden when you press Play. Switch it back on to play. The PlayMode tests also need it on.

---

## Shelf, products and shop upgrade (`Core/ShopSystem`, `UI/ShelfPanelView`) — KAN-56

**Where the goods are.** Finished goods live in `RunState.inventory.warehouse` (the bag) and `inventory.shelf`. Both are lists of `Stack { id, count }`; the `Stacks` helper adds, counts and takes. Nothing makes goods yet (cooking comes later), so the F1 button "ของเข้าคลัง +2" is the only way to get some.

| Script | Does |
|---|---|
| `ProductDefinition` | One product: `id`, `displayName`, `icon` (an emoji), `iconSprite` (optional picture), `category` (Food/Potion), `sellPrice`. A new product = a new asset in `Assets/Data/Products`, added to `GameConfig.products`. 17 exist, copied from the web prototype. |
| `ShopSystem` | The only writer of the shelf and the shop level. `TryStock`, `TryUnstock`, `StockAll` ("fill all"), `TryUpgrade`. Every refusal returns a short Thai message. `session.Shop` |
| `ShelfPanelView` | The window. One row per product that is in the warehouse or on the shelf, with -1, +1, +5. Also "เติมทั้งหมด", the upgrade button and ปิด (or Esc). Sends requests to `ShopSystem` and shows its message. |
| `ShelfRowView` | One row of that window. |

**Rules (numbers are in `GameConfig`, under Shop):**
- Shelf slots per level: 10 / 16 / 24 (`shelfCapacity`). The highest shop level is the number of entries.
- Upgrade price: 250 (1 to 2), 600 (2 to 3) (`shopUpgradeCosts`). The top level shows "ร้านใหญ่สุดแล้ว".
- The shelf can be changed in Preparation and Opening (`stockPhases`). The upgrade only in Preparation (`upgradePhases`). Otherwise a message such as "ยังไม่สามารถจัดชั้นวางได้ในช่วงเช้า".
- "Fill all" stocks in the order of `GameConfig.products`.
- Unsold goods stay on the shelf overnight (nothing clears the shelf).

**Open the window:** the "📦 ชั้นวาง" button next to the phase button. It refuses outside the stocking phases.

| I want to… | Edit |
|---|---|
| Change capacity or upgrade price | `GameConfig.asset` → Shop |
| Add a shop level | Add one number to both `shelfCapacity` and one to `shopUpgradeCosts`, and add a shelf with the matching `Visible From Level` in the scene |
| Change which phases allow stocking or upgrading | `GameConfig.asset` → Stock Phases, Upgrade Phases |
| Add a product | Create a Product asset, add it to `GameConfig.products` |
| Change the order of "fill all" | The order of `GameConfig.products` |
| Change window text | `ShelfPanelView.Draw`, `ShopSystem` (messages) |

**Emoji.** Emoji need a font that has them. `Assets/Fonts/NotoEmoji.ttf` (Noto Emoji, open licence, one colour) is a fallback of the Thai font asset, so any text can hold emoji. Real colour emoji or art would replace this.

**Traps.**
- The shop level lives in `RunState.shopLevel`; only `ShopSystem` should change it. The old debug "ระดับร้าน +1" is gone.
- `GameConfig.maxShopLevel` was removed. The highest level is now `shelfCapacity.Length`. An old `GameConfig.asset` just ignores the leftover value.
- `MainSceneBuilder` builds the UI (including the shelf window) but not the shop objects (they are hand-made in `Main.unity`).
- The Thai SDF font asset stores glyphs it drew at runtime, so it changes whenever you play. Expect it in `git status`.

**Product pictures.** A product shows its `iconSprite` if one is set, otherwise its `icon` emoji. This applies on the shelves in the shop (`ShelfUnit`: a sprite is scaled down to fit `Sprite Box`, 0.4 × 0.4 units) and in the shelf window (`ShelfRowView`: the `Icon` image, or the `IconText` emoji label). To change the size of the picture on the shelf edit `Sprite Box` on the shelf units. To add art: import the PNG as a Sprite and drag it into the product asset.


---

## Customers and selling (`Core/CustomerQueue`, `Shop/ShopFloor`, `Shop/CustomerAgent`) — KAN-55

**The flow.** When the Opening phase starts, the day's customers are lined up. One comes in every 1.7 seconds from the left, so **several are in the shop at once**. Each walks to a shelf, looks for 0.6 seconds, **takes what they want from the shelf by themselves**, pays, and walks out. The player does not serve anyone: the player keeps the shelf stocked. When the last customer has left the day moves to End of Day by itself, with a summary ("ปิดร้าน: ขายได้ 4 · พลาด 2 · รายได้ 136 · ชื่อเสียง -1"). This is how the web prototype worked.

**Rules (numbers are in `GameConfig`, under Customers):**

| Rule | Setting |
|---|---|
| Customers per day = base + reputation / N + random extra | `customersBase` 3, `reputationPerExtraCustomer` 10, `customersRandomExtra` 0..2 |
| A customer wants food, otherwise a potion; how many | `foodChance` 0.67, `minQuantity`/`maxQuantity` 1..2 |
| A new customer comes in every | `customerArrivalSeconds` 1.7 |
| Walking in, looking, giving up, walking out | `customerWalkInSeconds` 3.5, `customerBrowseSeconds` 0.6, `customerPatienceSeconds` 2.2 (from arriving), `customerWalkOutSeconds` 3 |
| Reputation +1 for every Nth sale in a day | `salesPerReputationPoint` 3 |
| Reputation lost when a customer finds nothing | `missedReputationPenalty` 1 |

- A customer takes one product of the kind they want, chosen at random among those on the shelf, at its `sellPrice`. They take `min(wanted, on the shelf)`. A partial sale still counts as a sale.
- If the shelf has nothing they want, they wait until `customerPatienceSeconds` and then leave. That costs reputation. **Goods put on the shelf while they wait still sell.**
- The shelf window **pauses the customers** while it is open (`GameManager.ShopPaused`), like the prototype, so there is time to restock.
- You can't close the shop while customers are coming or inside ("ยังมีลูกค้าอยู่ รอให้ลูกค้าออกจากร้านก่อน"). This is a `DayCycle` blocker added by `CustomerQueue`.
- Reputation 0 ends the run as usual. With a very low start reputation a few misses are enough.

| Script | Does | Does not |
|---|---|---|
| `CustomerQueue` | The rules: lines up the customers, lets time pass (`Tick`), sells, pays money and reputation, ends the phase. `session.Customers` | Pictures |
| `ShopDayData` / `ShopCustomer` (in `RunState`) | Who is still to come, who is in the shop (stage and time in it) and the day's totals. Saved, so Continue works in the middle of Opening. | Rules |
| `GameManager.Update` | The clock: calls `Customers.Tick(Time.deltaTime)` unless `ShopPaused`. | Rules |
| `ShopFloor` | One picture per customer in the shop. Places each from its stage and time: walking in, at the shelf, walking out. Never changes the queue. | Rules, time |
| `CustomerAgent` | One customer picture and its bubble: what they look for (`🍲×2`), then what they took (the product's emoji or sprite), or `💭❌` when they found nothing. | |

**Time.** Walking is a duration, not a distance. A customer is placed from `stage` and `stageTime`, so pausing, saving and loading need nothing special and the game doesn't depend on the pictures. If a scene has no `ShopFloor` the shop still works, just without pictures.

**Scene.** `Character/Shop Floor` has `ShopFloor` and an inactive child `Customer Template`. Every customer is a copy of the template, tinted a different colour by its id. They appear at `Leader Entrance` (off screen left), walk to a random visible shelf, and leave the same way.

| I want to… | Edit |
|---|---|
| Change how many customers come, what they want, the reputation rules | `GameConfig.asset` → Customers |
| Make customers faster or more patient | `GameConfig.asset` → Customers: time |
| Change the customer picture or bubble | `Character/Shop Floor/Customer Template` |
| Change where they stand | `Shop Floor` → Stand Height, Stand Spread |
| Test quickly | F1 "ของเข้าคลัง +2", open the shelf window, stock food, close it, press the phase button until Opening |

**Traps.**
- Only events (a customer comes, buys, gives up, leaves) are announced and saved; the passing of time alone is not. A save may therefore be up to one event old, which is fine.
- Tests that walk through Opening without any customers set `customersBase = 0` (the PlayMode fixture does it for you). Otherwise the shop can't be closed.
- `Main.unity` has the Message and Debug panels on top of the canvas, so windows don't hide messages.

---

## Town and stalls (`Core/TownSystem`, `UI/TownMapView`, `UI/StallPanelView`) — KAN-57, KAN-58

Built from the web prototype (F-011 to F-017), checked against the live site.

**The flow.** In the **Preparation** phase the "ไปเมือง" activity button (or the **M** key) opens the town map. The map has four stalls: ยายมะลิ (herbs), ลุงเบิ้ม (meat, vegetables, grain), น้องธารา (water, fruit) and จอมเวทโอม (inks and spell tomes). Each button shows the person and their closeness ("สนิท 2/10"). Pick one to go into the stall; "กลับแผนที่" or **Esc** goes back to the map, and "กลับร้าน" or **Esc** again goes back to the shop. The town is not available in any other phase (a message says why). The player never walks: it's a pop-up map, like the prototype.

**In a stall.** The vendor greets you. What they say depends on the closeness (3 levels: 0–2, 3–6, 7+) and is picked at random from their lines. The window shows the closeness as hearts and the discount, a **💬 talk** button, your money, and the goods:
- **Ingredients:** name, how many you have, and buy 1 / buy 5 with the price.
- **Inks** (tab): a locked ink shows what it needs ("🔒 ชื่อเสียงถึง 40", the best one also "❤ 3/10").
- **Tomes** (tab): "ซื้อตำราได้" or "🔒 ชื่อเสียงถึง 50", then "มีตำราแล้ว" once bought.
- Not enough money: the vendor says so, nothing is bought.

**Rules (numbers in `GameConfig`, under Town and stalls):**

| Rule | Value |
|---|---|
| Talk to a vendor | +1 closeness, once per vendor per day (`talkAffinity`) |
| Buy | +1 closeness for every 5 units bought from that vendor over the whole game (`purchasesPerAffinity`) |
| Most closeness | 10 (`maxAffinity`) |
| Discount | 3% per point (`discountPerAffinity`), so 30% at 10. Price = `max(1, round(base × (1 − closeness × 0.03)))` for each unit, then × the amount |
| Inks | Common always. Rare: the highest reputation ever reached is 40. Epic: 60. Legendary: 80 **and** 10 closeness with the ink vendor. They never lock again when reputation drops. |
| Tomes | Tier 2: highest reputation 20, 120 gold, 1 night to study. Tier 3: 50, 300 gold, 2 nights. They get the discount but do **not** count towards closeness. Each can be bought once. |
| Start of a game | meat 2, veg 2, grain 2, fruit 1, water 3, red root 2, cool leaf 1, detox grass 1, and 4 Common ink (`startMaterials`, `startInks`) |

| Script | Does | Does not |
|---|---|---|
| `TownSystem` | The only writer of vendor relations, ingredients and inks in the bag, and the tomes you own. Talks, buys, prices, unlocks. `session.Town` | Windows or words |
| `VendorDefinition` | One stall as an asset: person, stall name, emoji, map position, colours, what it sells, and everything it says | Rules |
| `IngredientDefinition`, `InkDefinition`, `TomeDefinition` | One item each, as assets, with prices and unlock numbers | |
| `TownMapView` | The map window and its vendor buttons. Opens through `GameManager.SetActivityHandler("town", …)`, handles M and Esc. | Buying |
| `StallPanelView`, `StallRowView` | The stall window. Sends requests to `TownSystem` and shows its answer and the vendor's line (typed out letter by letter). | Deciding a purchase |

**Where the data lives.**
- Vendors, ingredients, inks and tomes are assets in `Assets/Data/Vendors`, `Ingredients`, `Inks`, `Tomes`, listed in `GameConfig`.
- The run keeps closeness, units bought and "talked today" in `RunState.vendors` (`VendorRelation`), the ingredients in `inventory.materials`, the inks in `inventory.ink`, and bought tomes in `spellbook.ownedTomes`.
- The story events can already use the condition **VendorAffinity** with the vendor ID (`potion`, `food`, `water`, `ink`).
- The phase the town is open in is the phase of the "town" activity in `GameConfig.activities`: change it there.

| I want to… | Edit |
|---|---|
| Add a stall | New Vendor asset, add it to `GameConfig.vendors`; a button appears on the map by itself. Set its **Map Position** (0,0 bottom left, 1,1 top right) |
| Add or change something a stall sells | The vendor's lists; the item's asset has its price |
| Change what a vendor says | The Vendor asset (Greetings per closeness level, Small Talk, Thanks, Not Enough Money). What every vendor says when you get closer: `GameConfig.closerLines` |
| Change closeness or discount rules | `GameConfig.asset` → Town and stalls |
| Change unlock numbers of inks and tomes | The Ink or Tome asset |
| Change the window words | `StallPanelView.Draw`, `TownMapView.Draw`, `TownSystem` (messages) |
| Use a picture for an ingredient | The Ingredient asset's **Icon Sprite** |
| Start with different goods | `GameConfig.startMaterials`, `startInks` |

**Traps.**
- Learning a tome (studying at night) is not built. A bought tome stays "มีตำราแล้ว"; `spellbook.studyingTome` and `learnedSpells` are what the future study feature will set, and the stall already shows "กำลังเรียน" and "เรียนแล้ว" from them.
- Ingredients are not used yet: the cooking pot (Pairoj's branch) will take them from `inventory.materials`.
- Prototype quirk kept on purpose: prices round per unit, so a cheap ingredient can show no discount (vegetables stay 6 at 6%).
- The empty hearts and the heal icon use 🤍 and ➕ because the emoji font has no ♡ or ✚.
- New runs get the prototype's starting stock from `GameConfig`. A save from before the town loads fine (no relations, the stock it had).

## Stall surroundings (`Town/StallScene`, `Town/StallPart`)

Inside a stall, the surroundings are world objects and only the controls are UI.

| World objects (`=== ENVIRONMENT === / Stall Scene / Parts`) | UI (`MainCanvas / Stall`) |
|---|---|
| Background, Awning, Character, Counter, Goods | Speech bubble, mood, name, hearts, talk, money, tabs, goods list, back |

| Script | Job |
|---|---|
| `StallScene` | Shows the parts for one vendor, fits background and awning to the screen, hides them on leaving |
| `StallPart` | One picture: the vendor's sprite fitted into `size`, or a placeholder (emoji or flat colour) |

- **Managers and data:** reads `VendorDefinition` only. It changes no run data and listens to no events; `StallPanelView` calls `Show` and `Hide`.
- **Shop UI:** `StallPanelView.hideWhileOpen` turns off `HUD`, `Activities` and `PhaseAction` while a stall is open.
- **Sorting layer:** `Stall`, the last one, so it draws in front of the shop.

| To | Do this |
|---|---|
| Add a vendor's art | Open `Assets/Data/Vendors/VND_*` and drag sprites into **Art**. No code change. |
| Move or resize a part | Select it under `Parts`; change its position, and `Size` on `StallPart`. Tick `Parts` to preview. |

Positions are laid out for a 16:9 screen.

## Debug list of what the run owns (`UI/DebugInventoryView`)

Press **F1** (editor and development builds). The list on the left shows money, ingredients, inks, tomes, storage, shelf and each stall's closeness and total items bought; scroll for the lower part. It only reads the run and redraws on `GameSession.Changed`. It lives under `UI/Debug/Content`, so release builds remove it with the debug panel. Ingredients include the starting stock. Single purchases are not recorded. A new kind of goods needs one more `Section` in `Draw`.

## Party fight (KAN-52; step 1 of 3, KAN-64)

The party fights by itself. **So far only the debug button starts a fight** (F1, then `ทดสอบต่อสู้`): it uses `testParty` and `testMonsters` and pays and costs nothing. The fight in the Delivery phase, rewards and bosses on schedule are step 3 (KAN-66).

### Scripts
| Script | Job |
|---|---|
| `Core/Battle/BattleSystem` | All the rules. `Start`, `Tick`, `Close`, `CycleSpeed`; events `Changed` and `Effect`. Reached as `GameSession.Battle`. |
| `Core/Battle/BattleState` | The fight as data, saved in `RunState.battle`. |
| `Core/Battle/BattleConfig`, `SpellDefinition`, `MonsterDefinition` | Numbers, the 12 spells, the 12 monsters. Assets in `Assets/Data/Battle`. |
| `Core/Battle/ScrollCodes` | The words scrolls are written with. |
| `Battle/BattleScene` | Background and fighters as world objects under `=== ENVIRONMENT ===`. |
| `UI/BattleView`, `UI/BattleCardView` | Cards with bars, floating numbers, speed, result. |

`GameManager.Update` ticks the fight and `ShopPaused` pauses it. A fight blocks ending the phase and town activities. The background and fighters use `StallPart`, so a sprite replaces the emoji with no code.

### For whoever writes scrolls (the drawing desk)
The fight reads `PartyMember.spells`, a list of `ScrollSpell`: `type` = `dmg`, `shield`, `heal` or `debuff`; `element` = `fire`, `water`, `wind` or `earth`; `tier` = 1 to 3; `ink` = position in `GameConfig.inks` (0 = common); `accuracy` = 0 to 1.

### Not built yet
Element weakness, pressed (active) spells, Provoke, Revivify and choosing targets (KAN-65). Sunder is cast but changes nothing until elements exist.

| To | Do this |
|---|---|
| Balance the fight | `Assets/Data/Battle/BattleConfig` and the `SPELL_*` assets. |
| Add a monster | Create > Thirty Days > Battle > Monster, then add it to `BattleConfig.monsters`. |
| Change the test fight | `BattleConfig.testParty` and `testMonsters`. |
| Add art | `MON_*.sprite`; ally and background sprites on `Battle Scene`. |

## Animation and effects (`Presentation/`, `UI/SettingsView`)
Looks only: no game rule waits for any of it. Details in `VisualPolish/ANIMATION_SETTINGS.md`.

| Script | Job |
|---|---|
| `AnimationSettings` | the player's switches (PlayerPrefs) |
| `AnimationConfig`, `VfxConfig` | tuning assets in `Data/Presentation` |
| `ButtonFeel` | hover, press and click sparkle on a button |
| `VfxPlayer`, `VfxBatch`, `VfxShapes` | pooled particle effects above the UI |
| `SettingsView` | the settings window |
| `RowEntrance`, `Pop`, `ItemFlyer` | list rows, changed counts and flying items |
| `Town/TownScene`, `Town/TownHouse` | the town shown while the map is open |
| `ValuePulse`, `BannerView` | changed numbers and the day and phase ribbon |
| `PopUpBook` | the scene folding when going into and out of town shops |
| `PanelTransition` | windows and messages opening and closing |
| `UiTheme`, `ThemeSkin`, `TextSkin` | the look; real sprites go into `UiTheme` |
| `Editor/MainSceneBuilder.Presentation` | adds all of the above to the scene |
