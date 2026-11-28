# Jojolion — Animation Download Checklist

Tick each box when the clip is downloaded (FBX, Without Skin, 30 fps, Humanoid) and imported.
Mixamo names are SEARCH IDEAS only — the catalogue changes.

## Stage 1 — Core combat (MUST, first playable build)

### Shared (one clip → all 5 characters via Humanoid retargeting)
- [ ] Idle — idle / idle breathing / idle ready — In Place — Loop
- [ ] Walk — walk / walk forward / march — In Place — Loop
- [ ] Jump — jump / jump idle / leap — In Place — One-shot
- [ ] Block — block / guard / defend — In Place — Loop
- [ ] Hit — hit reaction / flinch / get hit — In Place — One-shot (0.35s)
- [ ] Death — death / fall down / collapse — In Place — One-shot

### Per-character (unique clip each)
- [ ] Jotaro Punch — punch / combo punch / right punch — In Place — 0.50s
- [ ] Jotaro Heavy — heavy punch / kick / uppercut — In Place — 1.00s
- [ ] Jotaro Ult — power up / energy blast / super punch — In Place — 1.45s
- [ ] Jotaro StandProj — energy blast / throw ball / cast spell — In Place — 0.8–1.0s
- [ ] Jotaro StandRush — combo punch / barrage / rapid punch — In Place — 0.6–0.8s
- [ ] Kakyoin Punch — punch / combo punch / right punch — In Place — 0.50s
- [ ] Kakyoin Heavy — heavy punch / kick / uppercut — In Place — 1.00s
- [ ] Kakyoin Ult — power up / energy blast / super punch — In Place — 1.45s
- [ ] Kakyoin StandProj — energy blast / throw ball / cast spell — In Place — 0.8–1.0s
- [ ] Kakyoin StandRush — combo punch / barrage / rapid punch — In Place — 0.6–0.8s
- [ ] Hol Horse Punch — punch / combo punch / right punch — In Place — 0.50s
- [ ] Hol Horse Heavy — heavy punch / kick / uppercut — In Place — 1.00s
- [ ] Hol Horse Ult — power up / energy blast / super punch — In Place — 1.45s
- [ ] Hol Horse StandProj — energy blast / throw ball / cast spell — In Place — 0.8–1.0s
- [ ] Hol Horse StandRush — combo punch / barrage / rapid punch — In Place — 0.6–0.8s

Stage 1 subtotal: 21 clips

## Stage 2 — Full roster (SHOULD)

- [ ] Polnareff Punch — punch / combo punch / right punch — In Place — 0.50s
- [ ] Polnareff Heavy — heavy punch / kick / uppercut — In Place — 1.00s
- [ ] Polnareff Ult — power up / energy blast / super punch — In Place — 1.45s
- [ ] Polnareff StandProj — energy blast / throw ball / cast spell — In Place — 0.8–1.0s
- [ ] Polnareff StandRush — combo punch / barrage / rapid punch — In Place — 0.6–0.8s
- [ ] DIO Punch — punch / combo punch / right punch — In Place — 0.50s
- [ ] DIO Heavy — heavy punch / kick / uppercut — In Place — 1.00s
- [ ] DIO Ult — power up / energy blast / super punch — In Place — 1.45s
- [ ] DIO Death — death / fall down / collapse — In Place — 2–3s

Stage 2 subtotal: 9 clips (cumulative 30)

## Stage 3 — Extra combat (SHOULD / NICE)

### Shared
- [ ] Crouch — crouch / crouch idle / duck — In Place — Loop — 1–2s
- [ ] Dash — dash / roll / dodge roll — In Place — One-shot — 0.3–0.4s
- [ ] Knockdown — knockdown / fall back / trip — In Place — One-shot — 1.0s
- [ ] GetUp — get up / rise / stand up — In Place — One-shot — 1–1.5s
- [ ] Win — victory / win pose / celebrate — In Place — Loop — 3–5s
- [ ] Lose — lose / defeat / kneel — In Place — Loop — 3–5s

### Per-character (unique)
- [ ] Taunt — taunt / laugh / point — In Place — One-shot — 2s (each char: 5 clips)
- [ ] Intro — intro / ready / stance — In Place — One-shot — 2–3s (each char: 5 clips)

Stage 3 subtotal: 16 clips (cumulative 46)

## Stage 4 — Story & cutscene (SHOULD / NICE)

### Shared
- [ ] TalkIdle — idle / idle talk / breathing — In Place — Loop — 2–4s
- [ ] WalkScene — walk / walk forward — In Place — Loop
- [ ] Photo — victory / pose / group — In Place — Loop (held)

### Per-character
- [ ] TalkPoint — point / gesture / talk (each char: 5 clips)
- [ ] TalkPalm — open hand / shrug / present (each char: 5 clips)
- [ ] Shock — shock / surprise / recoil (each char: 5 clips)
- [ ] Angry — angry / rage / shout (each char: 5 clips)
- [ ] Sad — sad / kneel / mourn (each char: 5 clips)
- [ ] DeathKneel — kneel / death / collapse (each char: 5 clips)
- [ ] PointForward — point / aim / direct (DIO/Pucci only: 2 clips)

Stage 4 subtotal: ~37 clips (cumulative ~83)

## Stage 5 — Puzzle & UI (NICE)

### Shared
- [ ] RoundWin — victory / win / celebrate — In Place — Loop — 2–3s
- [ ] RoundLose — lose / defeat / sad — In Place — One-shot — 2–3s
- [ ] PuzzleIdle — idle / idle ready — In Place — Loop — 2–4s
- [ ] CardPick — pick / reach / select — In Place — One-shot — 0.8–1.2s
- [ ] MatchOk — nod / yes / success — In Place — One-shot — 0.6–1s
- [ ] MatchBad — no / shake head / fail — In Place — One-shot — 0.6–1s

Stage 5 subtotal: 6 clips (cumulative ~89)

---

## Import settings (apply to EVERY FBX)
- [ ] Rig: Humanoid, Avatar = Create From This Model
- [ ] Apply Root Motion: OFF
- [ ] Loop Time: ON (Idle, Walk, Block, Crouch, Win, Lose, Photo, TalkIdle, WalkScene, PuzzleIdle, RoundWin, RoundLose)
- [ ] Loop Pose: ON (same clips as Loop Time)
- [ ] Loop Time: OFF (Punch, Heavy, Ult, Hit, Death, Jump, Dash, Knockdown, GetUp, Taunt, Intro, Stand*, Talk*, Shock, Angry, Sad, DeathKneel, PointForward, CardPick, MatchOk, MatchBad, RoundLose)
- [ ] Animation Events: HitboxOn at startup/length, HitboxOff at (startup+active)/length on Punch, Heavy, Ult

## Estimated total unique clips: ~60 (Stage 1–3) to ~89 (all stages)
