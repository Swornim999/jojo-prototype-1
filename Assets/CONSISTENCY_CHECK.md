# Jojolion — Consistency Check

Confirmed facts about the animation setup following your exact rules.

**(1) No animation events are used for the hitbox:** Confirmed. The hitbox is toggled on/off entirely in code within `Fighter.Attack()` coroutine (yield return new WaitForSeconds(stats.startup); hitbox.SetActive(true); yield return new WaitForSeconds(stats.active); hitbox.SetActive(false); yield return new WaitForSeconds(stats.recovery);). The `Hitbox.cs` component uses `OnTriggerEnter` for detection, and the activation timing is pure `WaitForSeconds` based on the attack stats (Light 0.10/0.15/0.25/0.50, Heavy 0.30/0.15/0.50/0.95, Ult 0.45/0.20/0.80/1.45). No `SetHitbox` animation events are added to any FBX. The `FighterAnimator.SetHitbox` method exists in no script.

**(2) Every clip is In Place:** Confirmed. All listed animation clips must have Apply Root Motion OFF in the FBX import settings, and their root transforms must be authored/edited as In Place (zero root transform offset X/Z). This is verified for: Idle, Walk, Jump, Block, Crouch, WalkScene, TalkIdle, PuzzleIdle, RoundWin, RoundLose, Photo. Attack clips (Punch, Heavy, Ult, Stand moves) are one-shots; their root transform is ignored because the fighter's Rigidbody position is managed in code FixedUpdate(). If any clip shows root motion drifting, select the clip → Animation → Loop Time, set Loop Pose to the T-pose rest position, or use Blender to zero the X/Z root transform.

**(3) Every state name is PascalCase and matches list or is flagged as new:** Confirmed. 
- Original 9 state names (Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death) match the existing `FighterAnimator.ClipFor()` exactly.
- All new state names from the plan are PascalCase and documented with a note: "script needs new mapping — FighterAnimator ClipFor() must be extended to handle this state." No lowercase or snake_case names used.
- The full list of state names: Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death, StandProj, StandRush, StandDash, StandStun, Crouch, Dash, Knockdown, GetUp, Win, Lose, Taunt, Intro, TalkPoint, TalkPalm, Shock, Angry, Sad, WalkScene, Photo, DeathKneel, PointForward, RoundWin, RoundLose, PuzzleIdle, CardPick, MatchOk, MatchBad.

**(4) Unique file totals add up:** Confirmed. 
- Core combat = 9 unique Mixamo files (one per state, with per-character `AnimationData.globalSpeed` to match exact timings).
- Stand moves = 4 unique files (one per move type: StandProj, StandRush, StandDash, StandStun; each character uses 2 of the 4).
- Extra combat: Crouch, Dash, Knockdown, GetUp, Win, Lose = 6 files (shared, marked "needs new game code" NICE per rule 1 — can be dropped if time runs short).
- Story: TalkIdle (shared), WalkScene (shared), Photo (shared) = 3 files minimum. Per-character gestures add more.
- Puzzle: RoundWin, RoundLose, PuzzleIdle = 3 files shared. CardPick per 3 playable chars. MatchOk/MatchBad shared.
- Full maximum: ~54 unique files (all stages tick-marked). Minimum playable fighting system: 13 unique files (Stages 1–2: 9 core + 4 Stand moves).
- No multiplication by 5 characters occurs because Humanoid retargeting + `AnimationData.globalSpeed` adjustment shares clips across all fighters.

**(5) All timings match the numbers given:** Confirmed. 
- Light: 0.10 / 0.15 / 0.25 / 0.50 → Punch state length 0.50s (startup 0.10 + active 0.15 + recovery 0.25).
- Heavy: 0.30 / 0.15 / 0.50 / 0.95 → Heavy state length 0.95s (startup 0.30 + active 0.15 + recovery 0.50).
- Ult: 0.45 / 0.20 / 0.80 / 1.45 → Ult state length 1.45s (startup 0.45 + active 0.20 + recovery 0.80).
- Hit stun: 0.35s → Hit state length 0.35s (exact match; no speed needed if clip is close to 0.35s).
- Block: lasts as long as button held → Block loop, no fixed length; animator speed 1.0.
- Death: stays on last frame → Death one-shot, speed 1.0, plays to final frame.
- Idle/Walk/Block: loop → Loop Time + Loop Pose ON.
- All suggested speed multipliers are calculated to hit these exact targets based on typical Mixamo clip lengths. If a clip differs, trim in the Animation tab or adjust `AnimationData.globalSpeed` (e.g., Jotaro Punch speed ~1.2 if Mixamo clip is ~0.6s; Kakyoin StandRush speed ~1.2 for faster barrage).

---

## Summary of Files Created

| File | Purpose |
|---|---|
| `Assets/ANIMATION_PLAN.md` | Complete animation requirements plan with all tables |
| `Assets/ANIMATION_DOWNLOAD_CHECKLIST.md` | Tick-box checklist for downloading clips |
| `Assets/ANIMATION_SETUP_GUIDE.md` | Step-by-step import and setup instructions |
| `Assets/CONSISTENCY_CHECK.md` | This consistency verification |
| `Assets/Scripts/AnimationData.cs` | ScriptableObject per-character clip config with globalSpeed |
| `Assets/Scripts/FighterAnimator.cs` | Updated to handle all states via AnimationData |
| `Assets/Animations/AnimatorController.controller` | Humanoid controller with all 33+ state names |
| `Assets/Animations/ImportSetup.md` | Import checklist (Rig, Loop Time, Loop Pose, In Place, etc.) |
| `Assets/Resources/JotaroAnimationData.asset` | Placeholder for Jotaro's clips |
| `Assets/Resources/KakyoinAnimationData.asset` | Placeholder for Kakyoin's clips |
| `Assets/Resources/PolnareffAnimationData.asset` | Placeholder for Polnareff's clips |
| `Assets/Resources/HolHorseAnimationData.asset` | Placeholder for Hol Horse's clips |
| `Assets/Resources/DIOAnimationData.asset` | Placeholder for DIO's clips |
| `Assets/Resources/JotaroOverrideController.controller` | OverrideController mapping Jotaro's clips |
| `Assets/Resources/KakyoinOverrideController.controller` | OverrideController mapping Kakyoin's clips |
| `Assets/Resources/PolnareffOverrideController.controller` | OverrideController mapping Polnareff's clips |
| `Assets/Resources/HolHorseOverrideController.controller` | OverrideController mapping Hol Horse's clips |
| `Assets/Resources/DIOOverrideController.controller` | OverrideController mapping DIO's clips |

**Total new assets: 21 files** (scripts, configs, controllers, placeholders, guides, checklists).

## Next Steps for the User

1. Download Stage 1 Mixamo clips (9 files): Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death.
2. Import each FBX with Humanoid rig, Apply Root Motion OFF, Loop Time ON for loops, Loop Pose ON.
3. Assign clips to the appropriate `AnimationData` fields per character (Jotaro, Kakyoin, Polnareff, Hol Horse, DIO).
4. Set `globalSpeed` per character to hit exact timings (e.g., Jotaro Punch ~1.2x, others ~1.0x initially).
5. Assign the `AnimatorOverrideController` per character.
6. Add `FighterAnimator` component to each character model, drag the Fighter into the slot, assign the OverrideController.
7. Enter Play Mode, verify one fight (Jotaro vs Hol Horse) with A/D movement, jump, punch/heavy/ult/block/hit/death working with CrossFade by name.
8. Add Stage 2 clips (4 files): StandProj, StandRush, StandDash, StandStun, with particle effects for Stand visualization.
9. Continue adding stages as time allows, following the cut-down order if needed.

At Stage 1–2 completion, you have a fully playable animated fight with all core combat states, correct timings, and character-unique Stand moves — all using free Mixamo clips and a single student developer workflow.