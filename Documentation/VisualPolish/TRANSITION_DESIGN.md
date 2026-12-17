# Storybook page turn (proposal, not built)

Used for: town map ↔ stall, stall ↔ stall, goods tabs (short version), shop ↔ town map.

## Idea
The old screen becomes a page that turns away and shows the new screen under it.

1. Block input (an invisible full-screen blocker, plus the keyboard shortcuts).
2. At the end of the frame, take a picture of the screen.
3. Put the picture on top and change the real content **immediately** underneath.
4. Turn the picture away: a 2D mesh that folds from right to left, with a paper back side, a soft shadow and a gold edge. A few sparkles follow the fold.
5. Remove the picture and unblock.

About 0.55 s; tabs 0.3 s. No 3D book.

## Why this way
- The new content is already in place, so nothing pops, overlaps or depends on the animation ending.
- It works for any future shop: the caller only passes "what to change".
- Cost: one screen picture per turn, released afterwards. Nothing runs when idle.

## Safety rules
- A second request during a turn finishes the first one, then starts.
- Loading a save, returning to the menu or destroying the object kills the turn and unblocks.
- With page turns off (or in tests) step 3 runs alone, with no picture.

API: `PageTurn.Play(Action changeContent)`.
