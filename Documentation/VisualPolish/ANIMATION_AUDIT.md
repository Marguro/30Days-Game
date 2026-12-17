# Animation audit (2026-12-17, branch `idle-fight`)

## What exists
- DOTween and DOTween Pro are installed. **No project script uses them.**
- No Animator, Timeline or coroutine animation in project scripts.
- Hand-made motion: vendor speech typewriter (`StallPanelView`), message timer (`MessageView`), customer walking (`CustomerWalker`), fight bump and floating numbers (`BattleScene`, `BattleView`).
- Views show and hide with `content.SetActive` (`ScreenView.Redraw`). Every window pops.
- **No settings menu and no settings save.**
- One overlay canvas at 1920×1080, built by `MainSceneBuilder`. Shop, stall and fight art are world sprites.
- Art is mostly flat colour and emoji. There are a few sprites in `Assets/Sprites/InProduction`.

## Findings that shape the plan
1. `DOTweenSettings.createASMDEF` is off. Our code lives in `ThirtyDays.Game.asmdef`, so it cannot see DOTween's UI, Sprite and TextMeshPro shortcuts. DOTween's "Create ASMDEF" must be run once.
2. Flat rectangles and emoji are the biggest gap from the reference. Motion alone will not close it; a panel and button theme is needed.
3. Views redraw on every game change, so effects must react to **changed values**, never to "redraw".
4. Keyboard shortcuts (1–9, M, Esc) skip buttons, so a transition must block them too.

## Priority list
| Priority | Item | Where | Animation |
|---|---|---|---|
| 1 | All buttons | every view | hover, press, click, disabled look |
| 1 | Stall and vendor change | `TownMapView`, `StallPanelView` | storybook page turn |
| 1 | Windows | shelf, town map, save slots, result, debug | fade and scale, dim behind |
| 2 | HUD values | `HudView` | count up or down, colour pulse, +/− number |
| 2 | Day and phase change | `HudView`, `PhaseActionView` | ribbon banner |
| 2 | Messages | `MessageView` | slide and fade |
| 2 | Goods rows, buy, stock, fill | `ShelfPanelView`, `StallRowView` | stagger in, pop on change, item flies to its place |
| 3 | Town map pins | `TownMapView` | stagger in, gentle float |
| 3 | Hearts and talk | `StallPanelView` | heart pop when closeness rises |
| 3 | Fight | `BattleView`, `BattleScene` | hit flash, smooth bars, result entrance, optional shake |
| 4 | Ambience | shop, stall, menu | drifting motes, idle breathing of characters, swaying awning |
| 4 | Main menu | `MainMenuView` | title reveal, buttons stagger in |

Not included: sounds, new character art, bloom and colour grading (the UI canvas is not affected by post-processing; can be judged later for world art).
