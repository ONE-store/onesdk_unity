# Endless Runner Sample — Coin Runner

*English · [한국어](README.ko.md) — the two say the same thing. Change one and change the other in the same commit.*

A 2D side-view runner. Landscape, one tap to jump, and it ends when you hit something.

All the game code lives in `Assets/Game/` and is bundled into a single assembly (`Sample.Game`).
`Assets/ThirdParty/` holds CC0 and OFL assets; their sources are in [LICENSES.md](../ThirdParty/LICENSES.md).

## Opening and playing it

Open the project with Unity 6000.5.2f1 and play `Assets/Game/Scenes/Game.unity`.
It is built on the assumption that the Game view is **1920x1080 landscape**. The player settings allow the two
landscape orientations only (`Assets/Tests/OrientationSettingsTests.cs` checks this, and also that no code sets
`Screen.orientation` at runtime — two places deciding the orientation will eventually disagree).

- Controls: space or a tap on the screen. The starting character (Scout) jumps once; a double jump in mid-air
  is an ability of the subscription characters (`Editor/CharacterLibraryBuilder.cs`)
- A short press jumps lower (variable jump height)

The title's top-right corner holds five icons: **License**, **Shop**, **Characters**, **Settings** and
**Credits**. The first two are the parts of this repository worth reading — License runs an App License Checker
query and shows the verdict with its raw ONE store code, Shop sells the coin packs and character passes. Their
screens, the grant ledger and the subscription cache live in this assembly (`UI/LicensePanel.cs`, `Shop/`); only
the plugin calls live in the wrappers under `Assets/OneStore/`.

There is only one scene. Title, pause, settings, credits, license and game-over are all UI panels in that same scene,
and restarting resets the run rather than reloading the scene. That is why coins and the best score never have
to survive a scene change.

`Assets/Game/Scenes/Playground.unity` is a scene for feel only. Its layout is fixed, so you can compare what
changing a jump value actually did. A randomly generated scene makes that comparison impossible.

## Structure

```
Assets/Game/
├── Runner/     Character, level generation, difficulty, run state, effects
├── Economy/    Coin wallet
├── UI/         Screen transitions and readouts (including the licence screen)
├── Shop/       Shop screen, coin grant + idempotent ledger, subscription acknowledge + cache, character entitlements, IAP debug panel
├── Core/       Saving, audio, strings, pooling, hit stop
├── Editor/     Tools that build scenes, prefabs, fonts and atlases
├── Prefabs/    20 chunks, 4 effects
├── Settings/   Tuning assets, biome palettes, characters (Characters/), ground materials (Ground/), stages and their cycle (Stages/), fonts, atlases
├── Art/        A solid-color sprite generated from code, the splash logo (SplashLogo), app icons (Icon/), the shop badge seal (Ui/)
└── Scenes/     Game, Playground
```

If you read only one file, read `Runner/PlayerMotor.cs`. All of the feel is there.

## Changing the numbers

No number is baked into the code. They all live as assets under `Assets/Game/Settings/` and can be changed
while playing.

| Asset | What it decides |
|---|---|
| `RunnerTuning.asset` | Forward speed, jump height and rise time, fall gravity multiplier, jump cut, coyote time, jump buffer, air jump count |
| `DifficultyCurve.asset` | Speed multiplier by distance, which chunk difficulty to use, speed interpolation time |
| `ChunkCatalog.asset` | The chunk list per difficulty tier |
| `ReviveSettings.asset` | Revive cost and count, invulnerability time, hazard clearing radius |
| `Stages/StageCycle.asset` | Stage order, length of one stage (600 m), transition band (200 m) |
| `Stages/<stage>.asset` | Palette, ground material, chunks, speed curve, coin density, environment (night, gravity, particles) |
| `Biomes/*.asset` | Per-biome sky, cloud, three terrain layers, canyon and silhouette colors, which silhouettes stand on the ridge (how dark the night is belongs to the stage: `StageEnvironment.Nightness`) |

A jump is written as "height + rise time" and speed and gravity are derived from those two, because those are
the two numbers a designer can judge by feel.

## Rebuilding the content

Scenes and prefabs are generated from code. A layout change then survives as a reviewable diff, and changing a
number reproduces the same arrangement exactly. The commands are in the `Sample` menu.

| Menu | What it does |
|---|---|
| Import TextMesh Pro Resources | Imports the TMP essentials (once, before generating fonts) |
| Rebuild Font Assets | Dynamic SDF for Titan One (Latin and digits) + Black Han Sans (Hangul) + Noto Sans KR (fallback), plus outline materials |
| Rebuild Biome Library | 5 biome palettes (the cycle asset is written by Rebuild Stage Library) |
| Rebuild Stage Library | 5 stages + `StageCycle` (600 m per stage, 200 m transition). Needs the biome palettes and the difficulty curve |
| Rebuild Ground Material Library | 5 ground materials + their cycle |
| Rebuild Character Library | 4 characters + the roster |
| Rebuild Chunk Library | 20 chunk prefabs + catalog + difficulty curve |
| Rebuild Effect Prefabs | Dust, sparkle, ring and burst prefabs |
| Rebuild Game Scene | The whole play scene |
| Rebuild Playground Scene | The feel-only scene |
| Rebuild Sprite Atlases | Gameplay and UI atlases (only sprites actually referenced) |
| Reimport Third-Party Assets | Forces `Assets/ThirdParty/` through the current import rules again |
| Preview Background (10x places) | Runs the stage cycle 10 times faster so every place shows up within seconds |
| Preview Background - Off | Back to the real distances (a test fails if the asset is saved with the preview on) |

Asset import settings (Bilinear, PPU 100, character pivots, Vorbis audio) are applied automatically on first
import by `Editor/ThirdPartyAssetPostprocessor.cs`. Values you tuned by hand on a single asset are left alone.

## The background

The terrain is three repeating strips from the art pack (distant mountains and two hill layers) and nothing
else. What makes a place look different is the color and the ridge silhouette, and
`Runner/BackgroundDirector.cs` changes those two with distance. It cycles grassland -> desert -> coast ->
mountains -> night every 600 m, blending into the next biome over the final 200 m.

Colors are interpolated continuously. Every tile in a band always has the same color, so a transition can never
show up as a line on a tile boundary. Silhouettes only change while off screen (`Runner/PropBand.cs`):
cross-fading silhouettes would leave a pyramid and a tree semi-transparent in the same spot, so instead a
silhouette that has passed comes back as the new biome's.

The sky has a sun, a moon, stars and birds. The sun and moon cross-fade in the same spot, and the stars
brighten with how dark the night is. A bird is two short bars folding and unfolding like wings. All three are
positioned **relative to the screen** rather than to the world (`Runner/SkyAnchor.cs`) — giving them a large
parallax depth instead makes the band wrap once a run passes a few thousand units, and the sun jumps across
the sky.

### Why vertical lines used to show (a record)

Twice someone reported broken vertical lines in the background, and the two causes were different.

1. **Canyon floor**: it used a dirt tile from Platformer Art Deluxe, and the tile art itself has a zigzag
   pattern. Repeating every 0.7 units, it read as a grid of vertical lines about 30 px apart. Replaced with a
   solid fill.
2. **Hill bands**: the strip is 1001 px wide and **the alpha of its first and last column is 191 and 63**. The
   art is drawn to be laid with a 1 px overlap, but it was being laid flush at 1001 px intervals, which put two
   semi-transparent columns side by side. Setting the tile spacing 2 px shorter than the sprite (9.99 units)
   tucks both soft columns under an opaque one, so the seam is opaque no matter which tile draws first.

## Performance

- GC allocation per frame in the gameplay loop is **0 B**. `Assets/Tests/AllocationTests.cs` measures it with
  profiler counters. It measures its own baseline and compares: a frame with everything in the game turned off
  and a frame while running must match. Expecting an absolute 0 does not work in the editor — with a frame cap
  on, whatever the editor does while Unity waits lands in the same frame's counter, and a completely frozen
  scene reports 47 KB (the same scene reports 275 B with the cap off). The cap is lifted while measuring
- Ground, coins, hazards and effects all come from pools. A pool is filled at startup and **never grows at
  runtime** — when it runs dry it logs an error and moves on. The intent is to expose a sizing mistake rather
  than quietly eat frames
- The distance readout changes every frame, so it writes straight into a character buffer instead of building
  a string (`UI/NumberText.cs`)

## Two UI layout rules

Both were settled only after a screenshot from a real device showed the problem.

**Height is budgeted against 940, not 1080.** The canvas scaler matches width and height equally, so on a
screen wider than the 1920x1080 reference the scale factor is pulled up by the width and the logical canvas
ends up **shorter** than the reference: 978 on a 2340x1080 phone, 966 at 20:9, about 943 at 21:9. Things
anchored to the middle and things anchored to an edge are measured in that same shrinking space, so a panel
that fits 1080 on paper is clipped top and bottom on a real handset. No panel here is taller than that number
(`ShortestHeight` in `Editor/UiBuilder.cs`).

In portrait the same effect took away **width**, and that is what once put the title's score and coin chips
hard against the screen edges. Turning the game over turns the squeeze over with it. The opposite limit is a
4:3 tablet, which scales down instead and hands back 1662 units across.

**Anything that goes inside a chip or a panel states its pivot.** Leaving a right-aligned readout on a center
pivot turns the offset from "the right edge is here" into "the center is here", and half the box ends up
outside. That is what clipped the coin readout off the right of the screen. `CreateNode` / `CreateText` /
`CreateImage` all take a pivot argument, and right alignment uses (1, 0.5).

## Verification

PlayMode tests live in `Assets/Tests/`. Run them from the Test Runner, or:

```bash
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testResults results.xml
```

They look at the things that are hard to see by eye.

- Measured feel: forward speed, jump apex, height on a short press, double jump, coyote jump
- Whether a generated level is actually completable, **by having a bot play it**. The chunk order is fixed by a
  seed, and per-frame progress is fixed with `Time.captureDeltaTime`. Left to real time, how busy the machine
  is changes the bot's decision interval and the same seed dies somewhere else — simply adding renderers to the
  background turned a seed that cleared 3 km into one that fell at 386 m
- Background: whether the outer columns of a terrain band really are semi-transparent, whether every band in
  the scene is laid at a spacing shorter than its art, whether the canyon floor is a flat untextured color,
  and, by distance, **whether the color the camera actually clears to is that biome's sky color**. The last one
  is checked by moving the character to the distance in question — the fifth biome is checked 2.55 km in, and the distance
  the background reads is the character's x, so moving it is the short road to the same input
- Chunk prefab inspection: whether a gap is within the budget for its difficulty, whether the ground on both
  sides is at the same height, whether there is still a platform to land on behind a spike
- Screen transitions, settings persistence, and the credits against `LICENSES.md`
- **Whether every Korean string in the UI is inside the Korean display typeface.** That face draws 2,733
  characters and Noto Sans KR takes the rest. The fallback means no glyph is ever missing, but pulling a single
  syllable of a sentence from Noto renders that one character in a completely different face, which is worse
  than using either face alone. When new copy falls outside the range, the test says which syllable
- GC allocation per frame

The bot injects jumps at the reader's seam (`PlayerInputReader.DriveJump`). Injecting through a virtual
keyboard instead means **a release and a press landing in the same frame collapse into one state change and the
press edge disappears** — roughly once in several hundred over a five-minute run, a jump silently does not
happen and the bot walks off a platform believing it jumped. On a device it is impossible to press and release
within one frame, so the game never meets this case. Everything behind the seam (latch, buffer, coyote, cut) is
the same code as the device path, and the device input path itself is verified on real hardware by
`PlaygroundPlayTests`.

The bot tests have found five design faults so far: a tier-3 gap only 0.25 units shorter than a single jump's
reach; a landing platform narrow enough to pass in 0.18 s at high speed; coins sitting below the jump arc so
they passed under the player's feet; a jump that dodged a spike and dropped straight into the next gap; and a
staircase chunk whose gap was within budget on width but, **combined with its height**, left only 0.24 units of
a full-speed jump's reach. None of them are visible by reading the code.

The chunk inspection test does not yet model "gap width + height" together. That is a known limit.

## Environment

- Unity 6000.5.2f1
- Target: Android, minSdk 26
- Input: the Input System package (the legacy `Input` API does not work in this project)
- No third-party Unity packages other than the local ONE SDK package (`com.onestorecorp.onesdk`); Unity IAP is not installed

## Related documents

- Repository overview: [`README.md`](../../../../README.md)
- The purchasing side: [`../OneStore/README.md`](../OneStore/README.md)
