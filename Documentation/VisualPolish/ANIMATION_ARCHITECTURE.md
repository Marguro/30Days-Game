# Animation architecture and plan (proposal, not built)

## Rules
- Game rules (`Core`) are never touched by animation. They change state at once; views only present it.
- No new Manager. Small components that are added to existing objects by `MainSceneBuilder`.
- One place for durations, easing and distances.
- One tween owner per object; tweens are killed in `OnDisable`, linked to their object, and ignore game speed.

## New parts (`Assets/Scripts/Game/Presentation/`)
| Part | Job |
|---|---|
| `AnimationConfig` (ScriptableObject) | durations, eases, scales, distances, stagger |
| `AnimationSettings` | the player's switches, saved with PlayerPrefs, with a changed event |
| `ButtonFeel` | hover, press, click, disabled look |
| `PanelTransition` | open and close of a window |
| `ValuePulse`, `BannerView` | changed numbers, day and phase ribbon |
| `PopUpBook` | pop-up book transition |
| `Ambient` | pooled motes, idle float and breathing |

## Existing scripts that change
| Script | Change |
|---|---|
| `ScreenView` | if `content` has a `PanelTransition`, use it instead of `SetActive`; a closing window stops taking clicks at once |
| `HudView`, `MessageView`, `ShelfPanelView`, `StallPanelView`, `TownMapView`, `BattleView`, `BattleScene` | call the parts above |
| `ActivityPanelView`, `TownMapView`, `ShelfPanelView` | ignore keys while a page is turning |
| `MainMenuView` | a settings button |
| `MainSceneBuilder` | theme and components, added to the open scene without rebuilding it |

## Settings (new window, opened from the main menu and the HUD)
Animations on/off (master) · UI · Page turns · Environment · Particles · Screen shake · Reduced motion.

Master off: everything is instant. Reduced motion: short fades only; no sliding, page fold, shake, floating or particles. There is no settings system today, so this is the first one; it is separate from save slots because it belongs to the player, not to a run.

## Performance
No tweens per frame, no layout animation (only transform, alpha, colour), pooled particles with a fixed cap, decorative things on their own canvas so they do not rebuild the UI.

## Setup needed once
DOTween Utility Panel → "Create ASMDEF", then add the references to `ThirtyDays.Game.asmdef`.

## Milestones (stop after each one so it can be played)
Done: 1 (with button feel and the particle effect player), 2 (theme), 3 (windows and messages) and 4 (now a pop-up book instead of a page turn).
5 (numbers and day or phase ribbon) is done too.
So is 6 (shelf and buying).
1. Foundation and settings window with the switches.
2. Theme (our own paper-and-gold frames drawn by us, navy buttons) and button feel.
3. Windows, popups and messages.
4. Storybook page turn.
5. HUD, day and phase feedback.
6. Shelf, buying and item movement.
7. Fight feel.
8. Ambience and main menu.
9. Performance check, final docs (`ANIMATION_SETTINGS.md`, `IMPLEMENTATION_REPORT.md`).

## Testing per milestone
Edit and Play mode tests; rapid repeated presses; load and menu during a tween; object destroyed during a tween; everything off; settings kept after restart; reduced motion. Feel itself needs a person to play.

## Pre-flight notes
- Affects `Main.unity`, so merging with Pairoj's mini-game branches needs care.
- KAN-52 steps 2 and 3 are not built; later fight UI must use these parts.
- Not verified yet: performance in a real build, behaviour of screen capture on other platforms.
