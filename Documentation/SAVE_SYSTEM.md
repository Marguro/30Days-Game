# Save and load system

## 1. What the player gets

| | |
|---|---|
| Slots | 1 autosave + 6 player slots (`GameConfig.manualSaveSlots`, 1–20) |
| Save | Any time during a run: the **เซฟ/โหลด** button, bottom right, in the shop, town, stalls and shelf window |
| Load | Same button, or **โหลดเกม** on the main menu |
| Continue | Main menu **เล่นต่อ** loads the autosave |
| Confirm | Loading, deleting and writing over a slot need a second press |
| Game over / win | The autosave is deleted. Player slots are kept |

The result screen has no save button. Saving is not possible from the main menu.

## 2. Files

In `Application.persistentDataPath` (on Windows: `%USERPROFILE%\AppData\LocalLow\<company>\<product>\`).

| File | Holds |
|---|---|
| `run.json` | Slot 0, the autosave. Same name as before slots, so old saves carry on |
| `slot1.json` … `slotN.json` | Player slots |
| `records.json` | Best result. Never touched by slots |
| `*.bak` | The version before the last write |
| `*.tmp` | Being written; replaces the real file when complete |
| `*.unreadable` | Copy of a broken or newer file, made before writing over it |

Format: `{"version":1,"savedAt":<UTC ticks>,"run":{ ...RunState... }}`. `savedAt` is missing in old saves.

## 3. Who does what

| Script | Job | Must not |
|---|---|---|
| `Save/SaveService` | Safe read, write and delete of one file | Know about the game |
| `Save/SaveManager` | Slots, file names, version, checking and repairing, the slot list cache | Change game state |
| `Save/SaveSlotInfo` | What the slot list shows about one slot | Hold the run |
| `Flow/GameManager` | `SaveToSlot`, `LoadSlot`, `DeleteSlot`, `ContinueGame`, autosave timing | Touch files itself |
| `UI/SaveSlotsView`, `SaveSlotRowView` | The window, confirm presses, pausing the shop | Decide what a save contains |

- **Data:** reads and writes `RunState` only.
- **Events:** autosave listens to `GameSession.Changed`. Loading raises `GameManager.SessionChanged`, then `StateChanged` (`Loading`, then `Playing`).
- **Depends on it:** `MainMenuView`, and every window that stays open (`StallPanelView`, `TownMapView`, `ShelfPanelView`) closes through `ScreenView.OnRunReplaced`.

## 4. Autosave

- A change waits `GameConfig.autosaveDelaySeconds` (1 s), then everything changed in that time is written once.
- It is written at once when the player leaves the run, loads another slot, or the app pauses or quits.
- Customers move without marking the run as changed, so leaving during **Opening** always writes.
- After loading a player slot, the autosave becomes that run.
- A crash can lose at most the last second of changes (and, during Opening, customer walking time).

## 5. Loading

1. The file is read and checked. If it fails, a message is shown and **the current run is left as it is**.
2. A broken main file falls back to `.bak`. A file from a newer version is refused, not replaced by the backup.
3. Values out of range are repaired (`SaveManager.Repair`), for example after a balance change.
4. A new `GameSession` and `EventRunner` are made. Nothing from the old run is reused.

## 6. Performance

- JSON is written without padding. A save is a few KB, so writing is on the main thread; no background threads.
- The slot list reads each file once and remembers it until that slot is written or deleted. Files changed outside the game while it runs are not noticed.
- Nothing is saved or read per frame.
- Not measured with a profiler.

## 7. Adding data to the save

1. Add a field to `RunState`, or to a class inside it (`[Serializable]`, public or `[SerializeField]`; no dictionaries).
2. Change it through a system that raises `GameSession.Changed`, or it will not be autosaved.
3. If an old save would have a bad default, fix it in `SaveManager.Repair`.
4. Never rename a saved field. If the meaning of a field changes, raise `SaveManager.Version` and convert in `Migrate`.
5. Add it to `SaveTests.FullRun`.

Not saved: which window is open, message toasts, and window positions.

## 8. A new window that must react to loading

Derive from `ScreenView` and override `OnRunReplaced` to close it. If it reads the Escape key, ignore the key while `game.ModalOpen` is true.

## 9. Tests

- `Tests/EditMode/SaveTests.cs`, `SaveSlotTests.cs`: files, slots, broken files, old saves.
- `Tests/PlayMode/MainSceneTests.cs`: saving and loading through the real buttons, from a stall, from the menu after game over, and with customers in the shop.
- Tests use a temporary folder (`GameManager.SaveDirectoryOverride`), never the player's saves.
