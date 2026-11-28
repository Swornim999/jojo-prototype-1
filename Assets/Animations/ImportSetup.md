# Jojolion — Animation Import & Setup Checklist

Apply to every FBX after download, before use.

## Rig
- [ ] Rig = Humanoid
- [ ] Avatar = Create From This Model (use the same avatar asset for all clips of a character, or one shared avatar for shared clips)
- [ ] Avatar Configuration: map all muscles, clear T-pose / crouched-pose warnings
- [ ] Animation Type = Humanoid (not Generic)

## Root motion (OFF — movement is Rigidbody-driven in code)
- [ ] Apply Root Motion = OFF on Animator component
- [ ] Bake Into Pose Position X/Z = OFF for walk clips (keep In Place)
- [ ] Loop Time = ON for looping clips (Idle, Walk, Block, Crouch, Win, Lose, Photo, TalkIdle, WalkScene, PuzzleIdle, RoundWin, RoundLose)
- [ ] Loop Pose = ON (same clips as Loop Time)
- [ ] Loop Time = OFF for one-shots (Punch, Heavy, Ult, Hit, Death, Jump, Dash, Knockdown, GetUp, Taunt, Intro, Stand*, Talk*, Shock, Angry, Sad, DeathKneel, PointForward, CardPick, MatchOk, MatchBad, RoundLose)

## Animation Events (frame-exact hitbox on/off)
Add two events per attack clip in the FBX Import Settings → Animation → Events:
- [ ] HitboxOn at normalized time = startup / length
- [ ] HitboxOff at normalized time = (startup + active) / length
- [ ] Function name: `SetHitbox` (bool parameter) on the fighter's Hitbox object

Example (Punch, length 0.50s): HitboxOn at 0.20 (frame 3 of 30fps), HitboxOff at 0.25 (frame 7/8).
Example (Heavy, length 1.00s): HitboxOn at 0.30, HitboxOff at 0.45.
Example (Ult, length 1.45s): HitboxOn at 0.31, HitboxOff at 0.45.

Re-add events after every FBX re-import (events live in the model import settings, not the clip asset).

## Animator Controller
- [ ] One Humanoid controller with empty states for every animation name above
- [ ] No transitions or parameters (states are played by name via CrossFade)
- [ ] One AnimatorOverrideController per character (Jotaro, Kakyoin, Polnareff, Hol Horse, DIO)
- [ ] OverrideController maps state names → that character's AnimationData clips

## Common problems & fixes
- T-pose: re-map the Humanoid avatar bones in the Avatar inspector.
- Crouched idle: check Avatar feet/hip height; re-import FBX.
- Sliding feet: Loop Time + Loop Pose + In Place walk + zero root transform in clip.
- Generic vs Humanoid warning: do not mix Generic clips on a Humanoid avatar; re-import all FBX as Humanoid with the same avatar.
