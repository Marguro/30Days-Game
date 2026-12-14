# Boss Countdown Design

**Status:** proposal. Items marked **PENDING** need designer approval.

## Rules
| Topic | Proposal |
|---|---|
| Start | when an event with the effect "start countdown" resolves. No fixed calendar day |
| Length | data on that event (example: 7) |
| Counting | store `targetDay = activationDay + length`. The activation day is not counted: activated on day D with 7, the fight is on day D+7 |
| Display | "บอสจะมาในอีก N วัน", `N = targetDay − day` |
| During | normal days and jobs continue; optional events at chosen values of N (**PENDING**) |
| Final preparation | End of Day on D+6 offers the boss job; Night is for scrolls; Delivery on D+7 hands them over and fights |
| Mandatory | yes; it cannot be declined or delayed |
| Interruptions | other events may show; no second countdown and no other ending. Only reputation 0 ends the run |
| Win | record it, then run the linked effect (for example an ending request) |
| Lose | **PENDING**. Proposed: the prototype's boss penalty (money −100, reputation −18) and the run continues; an event may start a new countdown. Alternative: defeat ending |
| Unlimited days | only relative days are stored, so it works on any day |

The prototype has a fight every day with bosses on 10, 20, 30; KAN-66 keeps bosses every 10 days. **PENDING:** do those stay alongside the story boss? Proposed: yes, and the story boss replaces a periodic one on the same day.

## States
```mermaid
stateDiagram-v2
  [*] --> Inactive
  Inactive --> Counting : countdown event
  Counting --> Counting : new day, N decreases
  Counting --> BossOffered : End of Day, target is tomorrow
  BossOffered --> Fighting : Delivery handover
  Fighting --> Won
  Fighting --> Lost
  Won --> [*]
  Lost --> Inactive : run continues (proposed)
  Counting --> [*] : reputation 0
  BossOffered --> [*] : reputation 0
```

## Save and restore
Save `countdownId, state, activatedDay, targetDay, bossId`, plus the offered job and its scrolls (the pending-party section). Remaining days are calculated, never stored. Loading does not re-fire the start event, because the event history is saved too.
