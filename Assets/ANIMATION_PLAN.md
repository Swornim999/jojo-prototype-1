# Jojolion — Complete Animation Plan

One-student, 26-week scope. Free Mixamo clips only. Humanoid rig, root motion OFF, CrossFade by name.
Mixamo names below are SEARCH IDEAS only — the catalogue changes. Download FBX "Without Skin", 30 fps, Humanoid.

## Naming convention
Animator states use PascalCase to match the script: `Idle Walk Jump Punch Heavy Ult Block Hit Death`.
New states follow the same pattern: `Crouch Dash Knockdown GetUp Win Lose Taunt Intro StandProj StandRush StandDash StandStun Talk TalkPoint TalkPalm Shock Angry Sad WalkScene Photo DeathKneel PointForward RoundWin RoundLose PuzzleIdle CardPick MatchOk MatchBad`.

## Attack clip length = startup + active + recovery (hit window inside)
| Clip | Length | Hit ON | Hit OFF |
|---|---|---|---|
| Punch | 0.50s | 0.10s (20% of clip) | 0.25s (50% of clip) |
| Heavy | 1.00s | 0.30s (30%) | 0.45s (45%) |
| Ult | 1.45s | 0.45s (31%) | 0.65s (45%) |
| Hit | 0.35s | full clip = hit stun | — |

## 1a) Core combat — all 5 fighters (Jotaro, Kakyoin, Polnareff, Hol Horse, DIO)

| State | Use / trigger | Loop | Length | Mixamo search (ideas only) | In Place | Prio |
|---|---|---|---|---|---|---|
| Idle | Neutral, state Idle | Yes | 2–4s | idle, idle breathing, idle ready | Yes | MUST |
| Walk | A/D move, state Walk | Yes | loop | walk, walk forward, march | Yes | MUST |
| Jump | Space, state Air | No | 0.6–0.9s | jump, jump idle, leap | Yes | MUST |
| Punch | LMB light, Attack light | No | 0.50s | punch, combo punch, right punch | Yes | MUST |
| Heavy | C heavy, Attack heavy | No | 1.00s | heavy punch, kick, uppercut | Yes | MUST |
| Ult | F ult, Attack ult | No | 1.45s | power up, energy blast, super punch | Yes | MUST |
| Block | R held, state Block | Yes | loop | block, guard, defend | Yes | MUST |
| Hit | Hit, state HitStun 0.35s | No | 0.35s | hit reaction, flinch, get hit | Yes | MUST |
| Death | HP 0, state Dead | No | 2–3s | death, fall down, collapse | Yes | MUST |

## 1b) Extra combat

| State | Use / trigger | Loop | Length | Mixamo search | In Place | Prio |
|---|---|---|---|---|---|---|
| Crouch | crouch hold | Yes | 1–2s | crouch, crouch idle, duck | Yes | SHOULD |
| Dash | dash input | No | 0.3–0.4s | dash, roll, dodge roll | Yes | SHOULD |
| Knockdown | heavy/ult knocks down | No | 1.0s | knockdown, fall back, trip | Yes | SHOULD |
| GetUp | stand up after knockdown | No | 1–1.5s | get up, rise, stand up | Yes | SHOULD |
| Win | round win | Loop | 3–5s | victory, win pose, celebrate | Yes | SHOULD |
| Lose | round lose | Loop | 3–5s | lose, defeat, kneel | Yes | SHOULD |
| Taunt | taunt input | No | 2.0s | taunt, laugh, point | Yes | NICE |
| Intro | round start | No | 2–3s | intro, ready, stance | Yes | NICE |

## 1c) Stand moves — each character uses TWO of four types

| State | Use / trigger | Loop | Length | Mixamo search | In Place | Prio |
|---|---|---|---|---|---|---|
| StandProj | Stand projectile | No | 0.8–1.0s | energy blast, throw ball, cast spell | Yes | MUST |
| StandRush | Stand rush barrage | No | 0.6–0.8s | combo punch, barrage, rapid punch | Yes | MUST |
| StandDash | Stand dash attack | No | 0.4–0.5s | dash, lunge, shoulder tackle | Yes | SHOULD |
| StandStun | Stand stun cast | No | 0.5s | stun, freeze, paralyze | Yes | SHOULD |

**Showing a Stand with no Mixamo Stand animation (cheapest first):**
1. Pose + particles: character plays StandProj/StandRush while a colored aura + hand particles spawn. Stand is implied.
2. Second model: simple Stand placeholder (capsule/low-poly) childed to hand, spawned on Stand move.
3. Invisible Stand: hitbox + particles + sound only.

## 1d) Story & cutscene

| State | Use / trigger | Loop | Length | Mixamo search | In Place | Prio |
|---|---|---|---|---|---|---|
| TalkIdle | dialogue breathing | Yes | 2–4s | idle, idle talk, breathing | Yes | SHOULD |
| TalkPoint | dialogue point gesture | No | 1.5–2s | point, gesture, talk | Yes | SHOULD |
| TalkPalm | dialogue open-palm gesture | No | 1.5–2s | open hand, shrug, present | Yes | SHOULD |
| Shock | surprise reaction | No | 1–1.5s | shock, surprise, recoil | Yes | NICE |
| Angry | angry reaction | No | 1–1.5s | angry, rage, shout | Yes | NICE |
| Sad | grief/death reaction | No | 1.5–2.5s | sad, kneel, mourn | Yes | NICE |
| WalkScene | scene walking | Loop | loop | walk, walk forward | Yes | SHOULD |
| Photo | group photo ending pose | Loop | held | victory, pose, group | Yes | SHOULD |
| DeathKneel | story death cinematic | No | 2–3s | kneel, death, collapse | Yes | SHOULD |
| PointForward | Pucci cliffhanger point | No | 1.5–2s | point, aim, direct | Yes | NICE |

## 1e) Puzzle & UI

| State | Use / trigger | Loop | Length | Mixamo search | In Place | Prio |
|---|---|---|---|---|---|---|
| RoundWin | won puzzle round | Loop | 2–3s | victory, win, celebrate | Yes | NICE |
| RoundLose | lost puzzle round | No | 2–3s | lose, defeat, sad | Yes | NICE |
| PuzzleIdle | waiting in puzzle | Loop | 2–4s | idle, idle ready | Yes | NICE |
| CardPick | selecting a card | No | 0.8–1.2s | pick, reach, select | Yes | NICE |
| MatchOk | correct match | No | 0.6–1s | nod, yes, success | Yes | NICE |
| MatchBad | wrong match | No | 0.6–1s | no, shake head, fail | Yes | NICE |

## Shared vs per-character
**Shared (one clip works on all 5 via Humanoid retargeting):** Idle Walk Block Hit Death Crouch Dash Knockdown GetUp TalkIdle WalkScene PuzzleIdle RoundWin RoundLose.
**Per-character (different clip for uniqueness):** Punch Heavy Ult StandProj StandRush StandDash StandStun Taunt Win Lose Intro TalkPoint TalkPalm Shock Angry Sad DeathKneel Photo PointForward.

**Cheap differentiation, same skeleton:** animation speed multiplier (Jotaro Heavy slower 0.9×, Kakyoin StandRush faster 1.2×), mirrored clips for left/right facing, different attack/Stand clips per character, tinted materials (Jotaro purple/blue, Kakyoin green, Polnareff silver, Hol Horse brown/gold, DIO gold/red), Stand particle color + hitbox size per character.

## Total clips
≈60 unique files to download (one clip can serve all 5 characters via Humanoid retargeting where shared).
