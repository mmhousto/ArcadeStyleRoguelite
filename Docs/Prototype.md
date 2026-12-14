# Ricomet Prototype (v0.8)

Gray-box prototype. v0.1 asked **is dashing fun?** v0.2 added the roguelite run loop
(waves and upgrades), v0.3 the Sector 1 boss, v0.4 a tutorial and a playtest bot, and v0.5
neon art, real UI, menus, settings and placeholder audio.
Everything is built from code at runtime: no prefabs, no art, no UI assets.

## Run it

1. Open the project in Unity 6000.3.
2. Open `Assets/Scenes/MainMenu.unity` (first in Build Settings) and press Play, or use
   **Ricomet > Playtest > Play From Main Menu**. `Prototype.unity` still starts a run directly.
3. Set the Game view to a landscape size (e.g. 1920x1080 or an iPhone landscape preset).

The first time Unity opens this version it imports the new PNG, WAV and TTF files and
creates `.meta` files for them. Commit those.

## Art and audio

- Shapes live in `Tools/generate_art.py` (SVG sources are written to `Art/Vector/`). Run
  `python3 Tools/generate_art.py` (needs `pip install cairosvg pillow numpy`) to re-export.
  Sprites are white and tinted in game, so the color rules stay in code.
- Sounds come from `python3 Tools/generate_audio.py` (needs `numpy`). To use a real sound,
  drop a WAV with the same name into `Assets/Resources/Audio/Sfx` or `/Music`.

## Controls

| | Touch / mouse | Gamepad | Keyboard |
|---|---|---|---|
| Aim | Press anywhere and drag back (slingshot) | Left stick points where you'll go | (mouse) |
| Dash | Release | A or RT | (mouse) |
| Cancel | Drag back to where you started, then release | Let go of the stick | |
| Pick upgrade | Tap a card | D-pad + A | 1 / 2 / 3, or arrows + Enter |
| Reroll | Tap Reroll | X or Y | R |
| End screen | Tap a button | A = main button, X/Y = New Run | Enter / R |

Debug keys: **B** toggles the standard wall bounce (on by default), **F** toggles the Focus limit,
**P** turns the playtest bot on/off, **T** resets the tutorial.

When a dash ends, a landing pulse (the ring) knocks back and briefly stuns enemies around you.
Taking a hit pushes enemies further away. Tune both under **Knockback** in `PrototypeTuning`.

## The run (Sector 1)

1. Four waves: Drifters only, then Darts, then Splitters, then everything.
2. Clear a wave (every enemy spawned and destroyed) for a time bonus if you beat par.
3. Pick 1 of 3 upgrades. One free reroll per sector.
4. After wave 4: one more upgrade, then the **Prism** boss.
5. Beat it for **Sector Clear**. Keep Going starts endless waves (with an upgrade first),
   or start a New Run.

## The Prism (boss)

- **Core** (two spinning triangles): a bumper. Dash into it to damage it and you ricochet off.
- **Shield ring**: one-way. Solid segments deflect dashes coming in (free, no wall bounce used),
  but you can always dash out. Slip through a gap, or bank a shot off the ring. The aim line
  shows deflections and the core ricochet.
- **Beams**: a thin flickering line warns where a beam will appear, then it sweeps. Beams and
  orbs only hurt you when you're stopped, like everything else.
- **Phases** at 66% and 33% (ticks on the health bar): more gaps but a faster shield that
  changes direction, more beams, orb rings, and Darts and Splitters as minions. It flashes
  and can't be hurt for a moment between phases.
- Damage to bosses: dash 2, Shockwave 1, other effects 0.5. Health 24, so about 12 dashes.
  Each dash hit refunds 0.75 of a charge, so keep attacking to keep moving.
- Orb rings never fire while beams are up: beams, then orbs, then beams.
  Tune it on the Prism object in the Inspector during Play (Health, shield radius, beam timings).

## Survival

- Clearing a wave repairs 1 shield.
- Charges recharge every 2 seconds while stopped, twice as fast while you have less than one.

## Sparks and the shop

- Enemies drop yellow **Sparks**. Dash through them, or get close and they fly to you
  (Magnet makes that range bigger). Sparks left on the field are collected when a boss dies.
- After each boss (except the last), the **shop** opens: 3 upgrades (Common 60, Rare 95,
  Epic 140, Legendary 190), Repair a shield (50), Reroll the upgrades (30, +20 each), Continue.
  A strong sector earns about 200 Sparks: enough for two things, not everything.
- In the **upgrade picker**, once the free reroll is used, more rerolls cost Sparks
  (30, +15 each, resetting each sector).

## Sector 2: Reactor

- **Turret** (ring with a barrel): barely moves, flashes orange, then fires an orb at you.
  Takes 2 hits.
- **Spike Mine** (star): drifts and explodes when destroyed, hitting enemies within 2.4 units.
  It hurts you too if you're stopped next to it when it blows; dashing through is safe.
- **Serpent** (boss): break its 16 body segments first. The armored head (white) is a bumper.
  Once the body is gone the head turns magenta and takes damage when you ricochet off it.
  It calls in minions from the start (more and nastier each phase) and fires orb spreads;
  phase 3 (head exposed) adds orb rings and a spinning shield ring around the head: slip through
  a gap and ricochet off the head 3 times (only dash hits count). One dash breaks at most 4
  segments, and it glows white (can't be hurt) for a moment each time its phase changes.

## Sector 3: Core

- **Phantom** (dashed triangle): solid for about 1 second out of every 3. Only then can it be
  hit, and only then can it hurt you.
- **Mender** (plus in a ring): hangs back and heals damaged enemies nearby every 3 seconds.
- **Hive** (octagon): takes 3 hits and releases up to 4 Drifters.
- **The Core** (boss): armored (white) while its nodes orbit. Destroy every node to expose it
  (magenta) for a few seconds, then ricochet off it. Orange flash = a shockwave ring is coming:
  be dashing when it passes. The arena shrinks at each phase.

## Evolutions

Own both parts and the evolution (Legendary) is guaranteed in your next upgrade offer:

| Evolution | Needs | Effect |
|---|---|---|
| Inferno Web | Plasma Trail + Rebound | Wall bounces erupt in shockwaves; trail lasts twice as long |
| Storm Core | Arc + Shatter | Arc +2 targets, Shatter +3 fragments |
| Meteor | Shockwave + Heavy | Bigger landing shockwave that deals 2 damage |
| Lightspeed | Reserve + Overdrive | +1 charge, 30% faster dashes, more energy per kill |
| Fortress | Bulwark + Barrier | +1 max shield, +1 Barrier charge per wave |

## Enemies

- **Drifter** (triangle): drifts toward you.
- **Dart** (arrow): stops, shows an orange line, then charges. Faded and harmless while recovering.
- **Splitter** (hexagon): slow, takes 2 hits, bursts into 2 small fast Drifters.

## Upgrades (18)

| Upgrade | Rarity | Effect | Max |
|---|---|---|---|
| Rebound | Common | +1 wall bounce per dash (1 is standard) | 3 |
| Seeker | Rare | Kills redirect your dash at the nearest enemy | 3 |
| Shockwave | Common | Landing blasts nearby enemies; radius grows | 3 |
| Plasma Trail | Rare | Dash leaves a trail that destroys enemies | 3 |
| Arc | Rare | Direct kills zap nearby enemies, +1 target per stack | 3 |
| Shatter | Epic | Direct kills burst into fragments | 2 |
| Reserve | Common | +1 dash charge | 2 |
| Siphon | Common | +0.1 kill refund | 3 |
| Clarity | Common | +50% Focus, faster charge regen | 2 |
| Overdrive | Common | Dash 20% faster and 15% farther | 3 |
| Bulwark | Rare | +1 max shield (and repair it) | 2 |
| Phase | Rare | Invulnerable briefly after each dash | 2 |
| Greed | Common | +25% Sparks | 3 |
| Magnet | Common | Sparks fly to you from farther away | 2 |
| Heavy | Rare | +1 dash damage (tough enemies, bosses) | 2 |
| Overload | Epic | Lightning nova every 10 combo | 1 |
| Barrier | Rare | Blocks one hit per wave, +1 per stack | 2 |
| Mine Layer | Common | Drops a mine where each dash starts | 2 |

Arc and Shatter only trigger from dash and Shockwave kills, so chains can't loop forever.
Upgrade offers and spawns use separate seeded random streams: the same seed always gives the
same spawns, whatever upgrades you take.

## Shards, comets and the Lab

Every run ends with Shards (see the end screen for the breakdown). Spend them on the main menu:

- **COMETS**: unlock and pick a comet. Each starts with an upgrade and has a passive.
- **LAB**: permanent upgrades (starting Sparks, free rerolls, focus, shop discount, more Shards,
  energy refund, a 4th upgrade choice, an extra shield).

Progress is saved in the `profile` slot. To start over, delete `profile.json` from the save folder
(`Application.persistentDataPath`). The bot playtest always uses a fresh profile.
To try comets quickly, give yourself Shards in a debug build by editing `profile.json` (`shards`).

## Daily Run, goals and style (0.9)

- **DAILY**: today's Daily Run (unlocks after 3 runs). One attempt per UTC day; Nova, no Lab, no
  revives. Starting it uses the attempt, so quitting doesn't give a retry.
- **GOALS**: today's three missions, the Daily Run status and the six feats. A feat's upgrade
  stays out of standard runs until it's earned.
- **STYLE**: skins and trails. The menu comet shows what's equipped.
- The **DAILY REWARD** popup appears on the first menu visit each UTC day.

Testing without waiting a day: **Ricomet > Saves > Reset Today's Daily Run and Reward**, **Unlock
Daily Run**, **Add 10,000 Shards** and **Add 100 Prisms**.

## Store and ads

Without the SDKs installed, the Editor uses a test store (free purchases) and test ads (a
2-second card; Skip gives no reward). Revive and Double Shards are on the end screen, the ad
reroll in the upgrade picker. Interstitials follow the design doc rules, so a fresh profile won't
see one for its first 3 runs and first day. Setting up the real SDKs: `Docs/Monetization.md`.

## Tutorial

Hints appear in a panel near the bottom of the screen while you play, from the first drag up
to the Prism. Each one disappears when you do what it says ("Nice!") and is saved, so it never
shows again. Hints about Darts, Splitters, the upgrade picker and the boss appear as soon as
they're relevant. Reset with **T** or Ricomet > Saves > Reset Tutorial.

## Playtest bot

- **Watch it:** Ricomet > Playtest > Watch Bot Play. It plays run after run (restarting 3
  seconds after each). Or press **P** any time during play to hand over / take back control.
  When watched, it aims like a player before each dash (0.45s real time, 0.2s for escapes), so
  the aim line, focus ring and slow motion show. Automated playtests dash instantly.
- **Record it:** Ricomet > Playtest > Record Bot Gameplay is Watch Bot Play with the debug line
  hidden. **H** hides or shows the debug line in any run. See `Docs/Marketing.md` for capture.
- **How it plays:** every 0.04s it simulates 216 dashes (72 directions x 3 powers, including
  wall bounces and shield ricochets), scores kills and boss hits against how dangerous each
  landing spot is, and keeps a charge in reserve for escapes.
- **Upgrades:** always a Rare or better card if one is offered (rarest first), otherwise
  Reserve > Siphon > Shockwave > Rebound > Overdrive > Clarity.
- **Automated runs:** Ricomet > Playtest > Run Bot Playtests opens the Test Runner. Under
  **PlayMode**, run `BotPlaytest`. It plays Sector 1 on seeds 101, 202 and 303 at 3x speed
  (a couple of minutes each) without touching your saves. A test fails if the bot dies.
- **Balance sweep (50 runs):** in the Test Runner under **PlayMode**, select `BotBalanceSweep`
  and click **Run Selected** (it's marked Explicit, so Run All skips it). The bot plays 50 full
  runs on seeds 1001-1050 with a fresh profile and the base `PrototypeTuning`, at 10x speed, and
  writes one row per run to `Logs/Playtests/sweep-<time>.csv`. Deaths don't fail it. Expect about
  an hour. Or from a terminal with the Editor closed (Windows; change the path to your Unity):
  ```
  "C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter BotBalanceSweep -testResults Logs\Playtests\sweep-results.xml
  ```
  Then `python3 Tools/analyze_playtests.py` reads the newest sweep and writes
  `sweep-<time>-analysis.md`: clear rate, where runs end, survival and hits per sector, boss
  pacing, what hits the bot, upgrades in wins vs losses, a verdict (too easy, about right, too
  hard) and suggestions. The targets are set for the bot, which plays far better than a person.
- **Reports:** `Logs/Playtests/` (Ricomet > Playtest > Open Playtest Reports) gets a Markdown
  report per run (outcome, time to boss, boss phase reached, hits taken and where, upgrades) and
  a line in `summary.csv` for comparing balance changes over time.

## Tuning

All numbers live in `PrototypeTuning`. To tweak them:

1. Assets > Create > Ricomet > Prototype Tuning.
2. Either put it at `Assets/Resources/PrototypeTuning.asset`, or drag it onto the
   **Prototype Bootstrap** object's `Tuning` field.
3. Change values in the Inspector, even during Play mode (most apply immediately; arena size,
   charges, shields and focus length apply on restart).

Set **Seed** on the bootstrap to a number to replay the same spawn pattern.

## Questions to answer while playing

- Does a full drag feel like the right dash length? Too short or too long?
- Is slow motion while aiming exciting, or does it slow the game down too much? Limited or unlimited Focus?
- Does the kill refund (0.35) keep you moving when you play well and punish misses enough?
- Is stopping dangerous enough? Too punishing?
- Does the landing pulse make stopping fair without making it too safe?
- Which upgrades feel great, and which feel like nothing happened?
- Is Sector 1 the right length (target 3-5 minutes)? Too easy / too hard?
- Prism: are the gaps readable? Is ricocheting off the shield fun or frustrating?
- Are the beam telegraphs long enough? Is the fight too long (24 health)?
- Does the picker break the flow, or is it a nice breather?
- Are the Darts readable? Is the warning long enough on a phone?
- Where does it start to feel hectic, and is that fun or frustrating?

## Known limits (on purpose)

- Placeholder art and audio (generated by the scripts in `Tools/`).
- Store, ads, cloud save and Game Center need their SDKs and dashboards set up (`Docs/Monetization.md`).
- No Prisms, cosmetics, season pass or subscription yet.
- Upgrades and waves are defined in code (`UpgradeCatalog`, `SectorCatalog`); they move to
  ScriptableObjects when they need icons and designer tuning.
