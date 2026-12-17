# Animation settings and effects (milestone 1)

## Player settings
"⚙️ ตั้งค่า" on the main menu and during a run. It stops the shop's clock while open. Esc closes it.

| Switch | `MotionKind` | Used by now |
|---|---|---|
| All animations (master) | all | yes |
| Menus and buttons | `Ui` | button grow and press |
| Pop-up scene | `Pages` | going into and out of town shops |
| Moving scenery | `Environment` | milestone 8 |
| Sparkle effects | `Particles` | click and preview sparkles |
| Screen shake | `Shake` | milestone 7 |
| Reduced motion | - | only UI fades stay; no scaling, sliding or particles |

Saved in PlayerPrefs (`animation.*`), so it is not part of a save slot.

## Tuning (Inspector, also while playing)
- `Assets/Data/Presentation/VfxConfig.asset`: every particle effect. Each has an `id`, colours, count, lifetime, size, speed, direction, spread, gravity, spin, spawn area, an optional own sprite and the switch that turns it off.
- `Assets/Data/Presentation/AnimationConfig.asset`: button hover size, press size, time, ease and click effect (empty = no click sparkle).

The builder never overwrites these two assets.

## For developers
- New effect: add an entry in `VfxConfig`, then call `VfxPlayer.Play("id", rectTransform)`.
- New button: add `ButtonFeel` and set its two references, or run the builder, which adds it to every button.
- New animated thing: ask `AnimationSettings.Allows(kind)` before moving, listen to `AnimationSettings.Changed`, kill tweens in `OnDisable`, and never let game logic wait for a tween.

## How effects are drawn
`VfxPlayer` has its own canvas (sorting order 100) above the UI. Particles are quads in one mesh per picture, in a fixed array (`maxParticles`). Unity's Particle System cannot draw over this kind of canvas, and the VFX Graph package is not installed, so neither is used.

## Look of the UI (milestone 2)
`Assets/Data/Presentation/UiTheme.asset` holds one style per kind of UI: background sprite, tint, text colour and highlight colour. The scene only says which kind each piece is (`ThemeSkin`, `TextSkin`).

**Putting in the real art:** import the sprite, set its **Border** in the Sprite Editor (so corners do not stretch), drag it into the style in `UiTheme`, keep the tint white. Nothing else changes. The sprites in `Assets/Sprites/Placeholder/UI` are made by the builder and can be replaced.

| Style | Used for |
|---|---|
| Screen | main menu, end screen |
| Window | windows, speech bubble, fight result |
| Button | all buttons |
| Bar | top bar, stall name bar |
| Row | goods, shelf and save rows |
| Card | fighter cards |
| Inset | scroll areas |
| Toast | short messages |
| Dim | the shade behind a window |

The debug panel, the town map drawing, health bars and icons are not themed.

## Windows and messages (milestone 3)
`PanelTransition` on a window's `Content`: fade and zoom (messages slide up). Times, start size, ease and slide distance are in `AnimationConfig`. A closing window ignores clicks at once; the game never waits for it. A change of screen, or a stall taking over, closes instantly. Code asks `IsShown`, not `activeSelf`.

To give a new window the same: add `PanelTransition` to its `Content` (or a line in `MainSceneBuilder.Transitions`).

## Pop-up book (milestone 4)
Going into and out of a town shop; see `TRANSITION_DESIGN.md`. Switch: "ฉากป๊อปอัป" (`MotionKind.Pages`), the master switch or reduced motion.

Tune in `AnimationConfig` under "Pop-up book": fold and stand seconds, delay between pieces, eases (`OutBack` gives the paper bounce), widening, UI fade and the end effect.

## Numbers and banners (milestone 5)
`ValuePulse` on energy, money, reputation and the stall's coins: counts to the new value, swells, turns green or red and shows +/−. A new or loaded run changes nothing. `BannerView` announces a new day, a new phase or a bigger shop. Times, size and colours are in `AnimationConfig` under "Numbers and banners". Switch: "แอนิเมชันเมนูและปุ่ม"; with it off the number changes at once and the ribbon appears without moving.

## Shelf and buying (milestone 6)
- `RowEntrance`: rows in the shelf and town shop lists come in one by one (on opening and on a goods tab).
- `Pop`: a row's count swells when it changes.
- `ItemFlyer` (on the effects layer): a bought item flies into the 🎒 bag; stocked goods fly to the shelf count, and back when removed.
- A shop upgrade sparkles.

Times, sizes and arc height are in `AnimationConfig` under "Lists and items". Switch: "แอนิเมชันเมนูและปุ่ม"; reduced motion keeps only the row fade.
