# Jojolion — Animation Setup Guide

Follow these steps in order to get your animations working. Total estimated time: 30-45 minutes.

## Step 1: Import Mixamo FBX Clips
1. Download the required Mixamo clips (see Animation Requirements Plan for exact names).
2. Place FBX files in `Assets/Mixamo/` (or your chosen folder).
3. Select each FBX, in the Inspector:
   - **Rig**: Humanoid
   - **Animation Type**: Humanoid
   - **Avatar**: Create From This Model (use the same avatar for all clips of a character group)
   - **Apply Root Motion**: OFF
   - **Loop Time**: ON for looping clips (Idle, Walk, Block, Crouch, Win, Lose, Photo, TalkIdle, WalkScene, PuzzleIdle, RoundWin, RoundLose)
   - **Loop Pose**: ON (same clips as Loop Time)
   - **Bake Into Pose**: Leave unchecked (keeps In Place)
4. Click **Apply** for each FBX.
5. In the Animation clip settings, ensure **Loop Pose** matches the T-pose at the loop boundary.

## Step 2: Assign AnimationClips to AnimationData Assets
1. Create AnimationData assets (already done in `Assets/Resources/`):
   - JotaroAnimationData
   - KakyoinAnimationData
   - PolnareffAnimationData
   - HolHorseAnimationData
   - DIOAnimationData
2. Select each AnimationData asset, in the Inspector you'll see fields for every animation state.
3. Drag your imported Mixamo clips into the matching fields:
   - **Core**: Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death
   - **Stand**: StandProj, StandRush, StandDash, StandStun
   - **Extra**: Crouch, Dash, Knockdown, GetUp, Win, Lose, Taunt, Intro
   - **Story**: TalkIdle, TalkPoint, TalkPalm, Shock, Angry, Sad, WalkScene, Photo, DeathKneel, PointForward
   - **Puzzle**: RoundWin, RoundLose, PuzzleIdle, CardPick, MatchOk, MatchBad
4. Set **globalSpeed** on each AnimationData asset to fine-tune clip lengths:
   - Jotaro Punch: speed ~1.2 (typical Mixamo punch ~0.6s → target 0.50s)
   - Jotaro Heavy: speed ~1.05 (typical ~1.0s → target 0.95s)
   - Kakyoin StandRush: speed ~1.2 (faster barrage)
   - Polnareff StandDash: speed ~1.1 (quicker lunge)
   - Others: speed 1.0 initially, adjust if needed.

## Step 3: Assign AnimatorOverrideControllers
1. Select each character's model in the scene.
2. Add `FighterAnimator` component (if not already present).
3. Drag the corresponding OverrideController into the `Animation Data` slot:
   - Jotaro → JotaroOverrideController
   - Kakyoin → KakyoinOverrideController
   - Polnareff → PolnareffOverrideController
   - Hol Horse → HolHorseOverrideController
   - DIO → DIOOverrideController
4. The OverrideController references the shared AnimatorController with all states, and each character's OverrideController maps state names → that character's AnimationData clips.

## Step 4: Set up Fighter components
1. Ensure each character has:
   - `Fighter` component
   - `Health` component
   - `Hitbox` child object (the script expects a `hitbox` GameObject field; create a cube in front of the fighter and assign it)
   - `Rigidbody` component (already required)
   - `FighterInput` component (KeyboardInput for player, DummyAIInput for AI)
2. Drag the Fighter into the `Fighter` slot on the `FighterAnimator` component.
3. Set the `blendTime` on FighterAnimator (0.1f is default, matches your code).

## Step 5: Verify the fight works
1. Enter Play Mode.
2. Press A/D to move, Space to jump, Left Click to punch, C for heavy, F for ult, R to block.
3. The FighterAnimator should CrossFade by state name automatically.
4. Hitboxes should activate at the correct frames (timed in code, not animation events).
5. If a clip plays too fast/slow, adjust the `globalSpeed` on that character's AnimationData asset.

## Troubleshooting
- **T-pose in scene**: Re-import the FBX → Rig → Humanoid → ensure all limb bones map correctly. Check the Avatar inspector.
- **Sliding feet**: Select the Walk clip → ensure Loop Time + Loop Pose are ON. If feet still slide, uncheck "Bake Into Pose Position Y" in the Animation import settings, or use Blender to zero the X/Z root transform.
- **Animation not playing**: Verify the Animator state name exactly matches the string returned by `ClipFor()`. The state names are PascalCase: `Idle Walk Jump Punch Heavy Ult Block Hit Death StandProj StandRush StandDash StandStun Crouch Dash Knockdown GetUp Win Lose Taunt Intro TalkTalkPoint TalkPalm Shock Angry Sad WalkScene Photo DeathKneel PointForward RoundWin RoundLose PuzzleIdle CardPick MatchOk MatchBad`.
- **Hitbox not activating**: The hitbox is timed in code (`Fighter.Attack()` coroutine), NOT by animation events. The animation just needs to look right against the code timings (Light 0.10/0.15/0.25/0.50, Heavy 0.30/0.15/0.50/0.95, Ult 0.45/0.20/0.80/1.45, HitStun 0.35). If the animation is longer/shorter, the `animator.speed` on the FighterAnimator compensates via `AnimationData.globalSpeed`.

## Priority Order for First Build
1. Download and import Stage 1 clips (9 files): Idle, Walk, Jump, Punch, Heavy, Ult, Block, Hit, Death.
2. Assign AnimationData assets with globalSpeed adjustments.
3. Assign OverrideControllers per character.
4. Verify one fight (Jotaro vs Hol Horse) end-to-end.
5. Add Stage 2 clips (4 files): StandProj, StandRush, StandDash, StandStun.
6. Playtest and adjust speeds as needed.

At that point you have a playable animated fight with all core combat states working.