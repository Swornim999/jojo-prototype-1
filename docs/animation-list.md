# Jojolion animation list

All Mixamo terms below are **search ideas only**. Mixamo's catalogue changes, so preview a clip before you download it.
This list replaces `Assets/ANIMATION_PLAN.md` and `Assets/ANIMATION_DOWNLOAD_CHECKLIST.md`.

## 0. Fix these first (found in your project, no downloads needed)

| # | Problem found | Fix |
|---|---|---|
| 1 | `Assets/Mixamo/FighterAnimation.controller` has states `' Idle'`, `' Punch'`, `' Block'` with a leading space, so `CrossFade("Idle")` cannot find them. | Rename them without the space. |
| 2 | `blendTime` is `1` in `SampleScene`. That is longer than a light attack (0.50 s) and hit stun (0.35 s). | Set it to `0.05`. Raise to `0.1` only if movement blends look harsh. |
| 3 | `X Bot@Combo Punch`, `X Bot@Falling Down` and `X Bot@Standing Idle To Fight Idle` are set to Generic. | Set Rig to Humanoid and click Apply. |
| 4 | Jump uses the same clip as Idle. Punch, Heavy and Ult all use Combo Punch. | Give every state its own clip. An Animator Override Controller swaps by **original clip**, so states that share a clip cannot be overridden separately. |
| 5 | `FighterAnimator` never plays the clips in `AnimationData`. Both branches cross-fade by state name. | Use one Animator Override Controller per character for different clips. |
| 6 | The files I checked for Jotaro in `Assets/Resources/` are XML with an all-zero GUID, not normal Unity assets. | Check them in the Inspector. Create new ones with `Create > Animator Override Controller`. |
| 7 | The imported clips I checked have Loop Time on, including Getting Hit (frames 0 to 138). | Turn Loop Time off for one-shots and trim them. |
| 8 | `FighterAnimator` only reacts to a state change, so a second hit during hit stun does not restart `Hit`. | Needs a small code change (a hit event that replays `Hit` from time 0). |

## Naming

- Keep the current names: `Idle Walk Jump Punch Heavy Ult Block Hit Death`.
- PascalCase, no spaces. Prefixes: `Stand*` (Stand moves), `Story*` (scenes), `Puzzle*` (puzzle battle).
- All characters use the **same state names**. Only the clips differ.
- Only the nine current names are triggered by code today. Every other state needs code (marked "new code").

## 1. Animation tables

IP = In Place. For clips without an IP option in Mixamo, use the import settings in section 4.

### 1a. Core combat

| State | Use and trigger | Loop | Length (s) | Search for | IP | Priority |
|---|---|---|---|---|---|---|
| `Idle` | `FighterState.Idle` | Loop | 2 to 4 | "fighting idle", "boxing idle", "ready stance" | Yes | MUST |
| `Walk` | `FighterState.Walk` | Loop | about 1 | "jog forward", "run forward", "walk forward" | Yes | MUST |
| `Jump` | `FighterState.Air` | One-shot, holds last frame | about 1.6 | "jump", "jumping up", "standing jump" | Yes | MUST |
| `Punch` | Attack, Light | One-shot | 0.50 | "jab", "punching", "cross punch" | Yes | MUST |
| `Heavy` | Attack, Heavy | One-shot | 1.00 | "hook punch", "roundhouse kick", "uppercut" | Yes | MUST |
| `Ult` | Attack, Ult | One-shot | 1.45 | "flying kick", "hurricane kick", "power punch" | Yes | MUST |
| `Block` | `FighterState.Block`, while R is held | Loop | hold | "block idle", "body block", "boxing guard" | Yes | MUST |
| `Hit` | `FighterState.HitStun` | One-shot | 0.35 | "hit reaction", "head hit", "getting hit" | Yes | MUST |
| `Death` | `FighterState.Dead` | One-shot, holds last frame | 1.5 to 2.5 | "knocked out", "falling back death", "dying" | Yes | MUST |

- Jump length: `jumpSpeed` 8 and gravity 9.81 give about 1.6 s of air time on flat ground.
- Walk: `moveSpeed` is 6 units per second. That is running speed, so a walk clip will slide. Use a jog or run clip.
- Attacks cannot start in the air in the current code, so you need no air attack clips.

### 1b. Extra combat

| State | Use and trigger | Loop | Length (s) | Search for | IP | Priority |
|---|---|---|---|---|---|---|
| `BlockHit` | A blocked hit lands (new code) | One-shot | 0.20 | "block reaction", "blocking hit", "guard impact" | Yes | SHOULD |
| `Stunned` | Victim of a stun move (new code) | Loop | 1.0 (proposed stun time) | "dizzy idle", "stunned", "drunk idle" | Yes | SHOULD |
| `Knockdown` | Hit by Ult and still alive (new code) | One-shot | 0.8 | "knockdown", "falling back", "sweep fall" | Yes | SHOULD |
| `GetUp` | After `Knockdown` (new code) | One-shot | 0.8 | "getting up", "stand up", "kip up" | Yes | SHOULD |
| `Win` | Match won (new code in `MatchManager`) | Loop | 2 to 4 | "victory", "victory idle", "cheering" | Yes | SHOULD |
| `Lose` | Time-out or story loss while alive (new code). A KO uses `Death`. | One-shot, holds | 2 to 3 | "defeated", "kneeling idle", "exhausted" | Yes | SHOULD |
| `Intro` | Before round start (new code) | One-shot | 1 to 2 | Reuse "Standing Idle To Fight Idle"; "ready", "warming up" | Yes | NICE |
| `Taunt` | Taunt key or AI idle (new code) | One-shot | 1.5 to 2 | "taunt", "come here gesture", "laughing" | Yes | NICE |
| `Dash` | Movement dash (no control yet) | One-shot | 0.30 | "dodge", "quick step", "dash forward" | Yes | NICE |
| `Crouch` | Crouch (no control yet) | Loop | 1 to 2 | "crouch idle", "crouching", "duck" | Yes | NICE |

### 1c. Stand moves

The timings are **my proposal**. Change them to match your `MoveData`.

| State | Use and trigger | Loop | Startup / active / recovery = total (s) | Search for | IP | Priority |
|---|---|---|---|---|---|---|
| `StandProj` | Projectile; spawn it at the end of startup | One-shot | 0.25 / 0.10 / 0.45 = 0.80 | "throwing", "magic attack", "casting spell" | Yes | SHOULD |
| `StandRush` | Fast multi-hit | One-shot (trim to length) | 0.20 / 0.60 / 0.30 = 1.10 | Reuse Combo Punch; "punch combo", "boxing combo" | Yes | SHOULD |
| `StandDash` | Moves forward and hits; code moves the body | One-shot | 0.20 / 0.25 / 0.35 = 0.80 | "shoulder charge", "lunge punch", "running punch" | Yes | SHOULD |
| `StandStun` | Freezes the opponent briefly | One-shot | 0.35 / 0.15 / 0.40 = 0.90 | "pointing", "spell cast", "area attack" | Yes | SHOULD |

**Proposed Stand moves per character** (your brief does not say which two each has):

| Character | Move 1 | Move 2 |
|---|---|---|
| Jotaro | `StandRush` | `StandStun` |
| Kakyoin | `StandProj` | `StandStun` |
| Polnareff | `StandRush` | `StandDash` |
| Hol Horse | `StandProj` | `StandDash` |
| DIO | `StandRush` | `StandStun` |

**How to show a Stand** (build in this order and stop when it looks good enough):

| Level | Method | Work |
|---|---|---|
| 1 | The user poses (the `Stand*` clip). A Particle System shows an aura and the hit effect. The hitbox does the damage. | Low |
| 2 | Ghost model: a second X Bot or Y Bot behind and beside the user, with a transparent URP Lit material in the character's colour. Remove its collider. It plays the same state name through its own Animator, and is shown only during Stand moves. | Medium |
| 3 | Level 2 plus after-images for rush: two or three fainter copies that start a few frames apart. | Medium to high |

Per move: projectile = glowing sphere or particle trail from the object pool. Rush = ghost punches with repeated hit sparks. Dash = Trail Renderer. Stun = screen tint, a ring effect, and the victim plays `Stunned` (or set the victim's `animator.speed = 0` for a time-stop look, then restore it).

### 1d. Story and cutscenes

All need new code that calls `FighterAnimator.PlayState`. Leave the `fighter` slot empty on scene actors so fight states do not override the scene.

| State | Use and trigger | Loop | Length (s) | Search for | IP | Priority |
|---|---|---|---|---|---|---|
| `StoryIdle` | Standing in dialogue | Loop | 3 to 6 | "breathing idle", "standing idle", "neutral idle" | Yes | SHOULD |
| `StoryTalk` | Speaker's default line | Loop | 2 to 5 | "talking", "conversation", "explaining" | Yes | SHOULD |
| `StoryPoint` | Accusing or decisive line; also the Pucci scene | One-shot | 1.5 to 2 | "pointing", "pointing forward", "point gesture" | Yes | SHOULD |
| `StoryShock` | Surprise | One-shot | 1 to 1.5 | "surprised", "reaction", "startled" | Yes | SHOULD |
| `StorySad` | Grief after a death | Loop | 3 to 5 | "sad idle", "crying", "mourning" | Yes | SHOULD |
| `StoryDeath` | Story death, quick fall | One-shot, holds | 2 to 3 | Reuse the `Death` clip | Yes | SHOULD |
| `StoryDeathKneel` | Slow, important death | One-shot, holds | 3 to 4 | "kneeling death", "dying slowly", "fall to knees" | Yes | SHOULD |
| `StoryPhotoA` | Group photo, confident pose; use for "yare yare" | Held pose | held | "standing pose", "arms crossed", "idle pose" | Yes | SHOULD |
| `StoryPhotoB` | Group photo, relaxed or cheerful pose | Held pose | held | "waving", "victory", "male pose" | Yes | SHOULD |
| `StoryWalk` | Walking into a scene (code moves the actor) | Loop | about 1 | "walking", "casual walk" | Yes | NICE |
| `StoryPalm` | Second dialogue gesture | One-shot | 1.5 to 2 | "talking gesture", "shrug", "hand gesture" | Yes | NICE |
| `StoryAngry` | Anger | One-shot | 1.5 to 2 | "angry", "angry gesture", "yelling" | Yes | NICE |
| `StoryThink` | Thinking; also used in the puzzle | Loop | 3 to 5 | "thinking", "looking around", "pondering" | Yes | NICE |

- Group photo: for each actor call `animator.Play("StoryPhotoA", 0, 0.4f)`, then set `animator.speed = 0`. A different time value on each actor gives different poses from one clip.
- Until `StoryWalk` exists, reuse `Walk` at a lower speed.
- Pucci: use a tinted placeholder with `StoryIdle` and `StoryPoint`. No extra clips.

### 1e. Puzzle battle and UI

All need new code in the `PuzzleManager`.

| State | Use and trigger | Loop | Length (s) | Search for | IP | Priority |
|---|---|---|---|---|---|---|
| `PuzzleIdle` | Waiting for a card | Loop | 3 to 6 | Reuse `StoryIdle` or `StoryThink` | Yes | SHOULD |
| `PuzzleRoundWin` | Player wins a round | One-shot | 1.5 to 2 | Reuse `Win` | Yes | SHOULD |
| `PuzzleRoundLose` | Player loses a round | One-shot | 1.5 to 2 | Reuse `Lose` or `StorySad` | Yes | SHOULD |
| `PuzzlePick` | Card chosen | One-shot | 0.8 | "picking up", "reaching", "button pushing" | Yes | NICE |
| `PuzzleMatch` | Correct pair | One-shot | 0.8 | "head nod", "agreeing", "fist pump" | Yes | NICE |
| `PuzzleMiss` | Wrong pair | One-shot | 0.8 | "head shake", "disappointed", "annoyed" | Yes | NICE |

## 3. Shared and per-character clips

| Shared by all five | Different per character, in order of value |
|---|---|
| `Walk Jump Block BlockHit Hit Stunned Knockdown GetUp Death` | 1. `Heavy` |
| All `Story*` and `Puzzle*` clips | 2. `Ult` |
| `StandProj StandRush StandDash StandStun` (each character has a different pair) | 3. Stand effects and colour |
| `Punch` (mirrored for some characters) | 4. `Idle` and `Win` (only if you have spare time) |

| Cheap trick | How | Limit |
|---|---|---|
| Override Controller | One base controller, one override per character | States need distinct base clips (fix 4) |
| Mirrored clip | In the FBX Animation tab, add a second clip and tick Mirror | For variety only. Facing is already handled by rotating the fighter. |
| Speed | Change speed on `Idle` and `Walk` per character | `FighterAnimator` resets `animator.speed` on each state change, so this needs code. Changing attack speed breaks hit timing unless you re-trim. |
| Tinted materials | Duplicate the model's materials for each character | None |
| Effects | Different Stand colour, particle shape, hit spark and sound | None |

Suggested colours (your choice): Jotaro dark blue, Kakyoin green, Polnareff silver, Hol Horse brown, DIO yellow.

## 4. Unity import and setup checklist

### Every animation FBX

- [ ] Rig: Animation Type `Humanoid`; Avatar Definition `Create From This Model`; Apply. Click Configure and check the bones are green.
- [ ] Animation tab: rename the clip from `mixamo.com` to the state name.
- [ ] Root Transform Rotation: Bake Into Pose on, Based Upon `Original`.
- [ ] Root Transform Position (Y): Bake Into Pose on, Based Upon `Feet` (try `Original` for `Jump`, `Death` and `GetUp` if they look wrong).
- [ ] Root Transform Position (XZ): Bake Into Pose off. With Apply Root Motion off, this discards horizontal travel. Check each clip in the scene.
- [ ] Apply Root Motion on every character Animator: off.
- [ ] Animator Update Mode: `Normal`, so hit stop also freezes the animation.
- [ ] Rotate the model child so it faces the fighter's local +X axis (usually Y = 90). Your code treats `transform.right` as forward.

### Looping

| Setting | States |
|---|---|
| Loop Time and Loop Pose on | `Idle Walk Block Stunned Win Crouch StoryIdle StoryTalk StorySad StoryThink StoryWalk PuzzleIdle` |
| Loop Time off | Everything else |

If `Block` visibly restarts, use a short non-looping "raise guard" clip that holds its last frame.

### Avatar masks

You do not need one for the playable build. The only likely use is an upper-body layer for talking while walking. Skip it.

### Hit timing

**Recommended: keep your code timers as the source of truth and trim each clip to fit them.** Your coroutine already switches the hitbox at exact times. Timers still work when you swap clips, can come from `MoveData` later, and can be tested without animation. Animation events can be missed when a cross-fade interrupts a clip, which can leave the hitbox on.

1. In the clip preview, find the contact frame `C` (the limb is fully extended) at 30 fps.
2. Choose a state speed `k` (1 or 2) in the Animator.
3. Set clip Start = `C - startup × 30 × k`, and End = `Start + total × 30 × k`.
4. If Start is below 0, use a smaller `k` or a different clip.

| Attack | Frames at k = 1 | Frames at k = 2 |
|---|---|---|
| `Punch` | `C - 3` to `C + 12` | `C - 6` to `C + 24` |
| `Heavy` | `C - 9` to `C + 21` | `C - 18` to `C + 42` |
| `Ult` | `C - 13.5` to `C + 30` | `C - 27` to `C + 60` |

State speed belongs to the base controller, so every override clip for that state must be trimmed for the same `k`. Your current controller uses speed 2 on `Punch`, `Heavy` and `Ult`.

**If you must use animation events** (for example because your marking asks for them), add this script to the object that has the Animator. Events only reach scripts on that object.

```csharp
using UnityEngine;

// Receives animation events on the model and forwards them to the fighter.
public class AnimationEventRelay : MonoBehaviour
{
    public Fighter fighter;

    public void HitboxOn()
    {
        if (fighter.State == FighterState.Attack) fighter.hitbox.SetActive(true);
    }

    public void HitboxOff() => fighter.hitbox.SetActive(false);
}
```

In the FBX Animation tab, open Events and add `HitboxOn` and `HitboxOff` at these normalized times:

| Attack | `HitboxOn` | `HitboxOff` |
|---|---|---|
| `Punch` | 0.20 | 0.50 |
| `Heavy` | 0.30 | 0.45 |
| `Ult` | 0.31 | 0.45 |

You must then also remove the `hitbox.SetActive(true)` line from `Fighter.Attack`. Keep the `SetActive(false)` lines in `Fighter.cs` as a safety net. Do not run both systems to switch the hitbox on.

Use events freely for sound and particles, where a missed event is harmless. Each such event needs a receiver method with the same name.

### Common problems

| Problem | Likely cause | Fix |
|---|---|---|
| T-pose | State has no clip, Animator has no Avatar or controller, or the rig is invalid | Assign the Motion, Avatar and controller; check Configure |
| "State could not be found" | Name mismatch, including spaces | Match the name exactly |
| Binding warning (Generic clip on Humanoid) | Clip still imported as Generic | Set Humanoid, Apply, reassign the Motion if it is empty |
| Crouched, sunk or floating | Wrong Root Transform Position (Y) setting, or the model child is offset | Try `Feet` or `Original`; set the model's local Y so the feet meet the floor (about -1 for your 2-unit capsule) |
| Sliding feet | Clip speed does not match 6 units per second | Use a jog or run clip, adjust the `Walk` state speed, or lower `moveSpeed` |
| Model drifts away and snaps back | Horizontal travel is still in the clip | Download In Place; check the XZ setting |
| Faces the camera or the wrong way | Model child rotation or root rotation setting | Rotate the child; check Root Transform Rotation |
| Plays once and freezes | Loop Time off | Turn it on for looping states |
| Attack barely visible | Blend time too long | `blendTime` 0.05 |
| Arms pass through the body | Retargeting between different proportions | Adjust Arm Space in Mixamo before download, or pick another clip |

## 5. Download and import order

| Stage | Do this | Done when | New clips |
|---|---|---|---|
| 0 | Apply the fixes in section 0 to the clips you already have | Idle, Walk, Block, Hit and Death play on the player | 0 |
| 1 | Download `Punch`, `Heavy`, `Ult`, `Jump`; replace the walk with a jog if it slides; trim attacks; give the enemy a model | Two animated fighters complete a match | 4 (plus an optional jog) |
| 2 | Combat reactions and match end | Block, stun, knockdown and win read clearly | 6 |
| 3 | Stand clips (Combo Punch covers `StandRush`) | All four move types animate | 3 |
| 4 | Story set, including both photo poses | All story scenes can play | 8 |
| 5 | `Heavy` and `Ult` for the other four characters, then override controllers | Characters feel different | 8 |
| 6 | NICE clips | Polish | 10 |

**Estimate:** 7 clips already in the project, plus 4 MUST, 25 SHOULD and 10 NICE new downloads = **46 clips** (39 new downloads). The optional jog adds 1. A Y Bot model download is separate. Download all clips on the same Mixamo character (X Bot); Humanoid retargeting applies them to the others.

## 6. Cut-down order

If you run short of time, cut from the top. Do not skip ahead.

| Order | Cut | Replace with |
|---|---|---|
| 1 | `Crouch`, `Dash`, `Taunt` | Nothing |
| 2 | `PuzzlePick`, `PuzzleMatch`, `PuzzleMiss` | Card and UI effects |
| 3 | `StoryWalk`, `StoryPalm`, `StoryAngry`, `StoryThink`, `Intro` | `Walk`, `StoryTalk`, `StoryIdle`, "Ready" UI text |
| 4 | Stand after-images, then ghost models | Particles and colour |
| 5 | Per-character `Ult` | Shared `Ult` with different effects |
| 6 | Per-character `Heavy` | Shared or mirrored `Heavy` |
| 7 | `Knockdown`, `GetUp` | `Hit` |
| 8 | `BlockHit`, `Stunned` | Spark effect; frozen Animator with a tint |
| 9 | `StoryShock`, `StorySad`, `StoryDeathKneel`, `StoryPoint` | Dialogue text, camera, fade, `StoryDeath` |
| 10 | `StoryPhotoA`, `StoryPhotoB`, `Win`, `Lose` | Frozen idle poses and UI text |

**Never cut:** the nine core states and one readable effect for each Stand move type.

| Risk | What to do |
|---|---|
| A suitable clip is not on Mixamo | Spend at most 15 minutes, then take the closest clip |
| Trimming takes too long | Finish the three base attacks before any variants |
| Retargeting looks wrong | Test each new clip on the model as soon as you import it |
| Using assets outside your licence or module rules | Record the source of every clip for your report; check Mixamo's current terms and your module's rules |
| Large binaries in Git | Your `.gitattributes` sends FBX to Git LFS (`git lfs` 3.7.1 is installed). Run `git lfs install` before committing them. |

## 7. Download checklist

Download settings: FBX for Unity, Without Skin, 30 fps, In Place where offered. Tick a box only after the clip is imported and tested in the scene. "Have" means the file exists but still needs the section 0 checks.

| Done | # | Clip | Also covers | Priority | Stage |
|---|---|---|---|---|---|
| ☐ | 1 | `Idle` (have: Fighting Idle) | | MUST | 0 |
| ☐ | 2 | `Walk` (have: Walking) | `StoryWalk` until clip 37 | MUST | 0 |
| ☐ | 3 | `Block` (have: Body Block) | | MUST | 0 |
| ☐ | 4 | `Hit` (have: Getting Hit) | | MUST | 0 |
| ☐ | 5 | `Death` (have: Falling Down, check the look) | `StoryDeath` | MUST | 0 |
| ☐ | 6 | `StandRush` (have: Combo Punch) | | SHOULD | 0 |
| ☐ | 7 | `Intro` (have: Standing Idle To Fight Idle) | | NICE | 6 |
| ☐ | 8 | `Punch` | | MUST | 1 |
| ☐ | 9 | `Heavy` | | MUST | 1 |
| ☐ | 10 | `Ult` | | MUST | 1 |
| ☐ | 11 | `Jump` | | MUST | 1 |
| ☐ | 12 | `BlockHit` | | SHOULD | 2 |
| ☐ | 13 | `Stunned` | | SHOULD | 2 |
| ☐ | 14 | `Knockdown` | | SHOULD | 2 |
| ☐ | 15 | `GetUp` | | SHOULD | 2 |
| ☐ | 16 | `Win` | `PuzzleRoundWin` | SHOULD | 2 |
| ☐ | 17 | `Lose` | `PuzzleRoundLose` | SHOULD | 2 |
| ☐ | 18 | `StandProj` | | SHOULD | 3 |
| ☐ | 19 | `StandDash` | | SHOULD | 3 |
| ☐ | 20 | `StandStun` | | SHOULD | 3 |
| ☐ | 21 | `StoryIdle` | `PuzzleIdle` | SHOULD | 4 |
| ☐ | 22 | `StoryTalk` | | SHOULD | 4 |
| ☐ | 23 | `StoryPoint` | Pucci scene | SHOULD | 4 |
| ☐ | 24 | `StoryShock` | | SHOULD | 4 |
| ☐ | 25 | `StorySad` | | SHOULD | 4 |
| ☐ | 26 | `StoryDeathKneel` | | SHOULD | 4 |
| ☐ | 27 | `StoryPhotoA` | | SHOULD | 4 |
| ☐ | 28 | `StoryPhotoB` | | SHOULD | 4 |
| ☐ | 29 | Kakyoin `Heavy` | | SHOULD | 5 |
| ☐ | 30 | Kakyoin `Ult` | | SHOULD | 5 |
| ☐ | 31 | Polnareff `Heavy` | | SHOULD | 5 |
| ☐ | 32 | Polnareff `Ult` | | SHOULD | 5 |
| ☐ | 33 | Hol Horse `Heavy` | | SHOULD | 5 |
| ☐ | 34 | Hol Horse `Ult` | | SHOULD | 5 |
| ☐ | 35 | DIO `Heavy` | | SHOULD | 5 |
| ☐ | 36 | DIO `Ult` | | SHOULD | 5 |
| ☐ | 37 | `StoryWalk` | | NICE | 6 |
| ☐ | 38 | `StoryPalm` | | NICE | 6 |
| ☐ | 39 | `StoryAngry` | | NICE | 6 |
| ☐ | 40 | `StoryThink` | `PuzzleIdle` | NICE | 6 |
| ☐ | 41 | `PuzzlePick` | | NICE | 6 |
| ☐ | 42 | `PuzzleMatch` | | NICE | 6 |
| ☐ | 43 | `PuzzleMiss` | | NICE | 6 |
| ☐ | 44 | `Taunt` | | NICE | 6 |
| ☐ | 45 | `Dash` | | NICE | 6 |
| ☐ | 46 | `Crouch` | | NICE | 6 |
