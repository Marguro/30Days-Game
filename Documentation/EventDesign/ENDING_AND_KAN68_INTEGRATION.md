# Endings and KAN-68 Integration

**KAN-68** is the Jira story "reputation 0 ends the game, with a result page" (epic KAN-53). Its criteria: immediate closure at 0; summary with days, win/lose, shop level and grade; saved best record; return to title or restart; never stuck without a result; **winning connects to the event system when ready**. Story endings and ending art are out of its scope.

## Relationship
```mermaid
flowchart LR
  C[Event conditions] --> EV[Event]
  EV --> CD[Boss countdown]
  CD --> BF[Boss fight]
  BF -- win --> EV2[Victory event]
  EV2 --> RQ[GameManager.RequestEnding]
  BF -- lose --> PEN[Penalty]
  PEN --> REP[Reputation]
  REP -- reaches 0 --> GM[Defeat, no event needed]
  RQ --> R[Result screen KAN-68]
  GM --> R
```

## Interface between the two
`RequestEnding(endingId, outcome)`:
- accepted only while a run is being played; the first request wins;
- defeat at reputation 0 takes precedence over a victory requested at the same moment;
- the result screen shows the outcome and, if the ending has one, designer text and art.

Defeat does not depend on the event system, so KAN-68 can be finished first. Nothing requests a victory until story E7. There is no day-30 condition.

## Questions for Game Designer (เจ)
1. What makes the player win: the story boss alone, or a boss plus thresholds?
2. Is there one winning ending or several? What selects each?
3. Does the run stop after winning, or can the player keep playing (endless)?
4. Does losing the story boss end the run?
5. What text and art does each ending show?
6. How should a victory rank against a long losing run in the best record?
