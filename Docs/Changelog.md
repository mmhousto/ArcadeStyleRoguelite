# Ricomet Changelog

Versions are 0.x during development; 1.0 is launch. Each version has its own `v<version>` branch.

## 1.0: Launch (in progress)

- **Ad privacy**: players in the EEA, UK and Switzerland choose on the main menu, before ads
  start, whether ads may be personalized. Everyone can change it in Settings > Ad privacy.
  LevelPlay gets GDPR consent and "do not sell" from the choice, and the tracking prompt only
  shows if personalized ads are allowed.
- **Delete my data** (Settings): deletes the cloud save and cloud account, then the saves on the
  device, and restarts at the main menu. Settings are kept.
- **Fewer interstitials**: at most one every 10 runs (was every 3).
- **HUD upgrade row**: bigger frames with smaller icons, so icons no longer spill over the frame.
  Tiles stop before the boss health bar and overlap (newest on top) when they run out of room;
  past that, the oldest collapse into a "+N" count.
- **Endless bosses**: a boss after every 4 endless waves, cycling Prism, Serpent, Core. Each one
  has 25% more health (Serpent: more body segments and head hits) and 25% more minions than the
  last, starting at 125%. Endless bosses don't count as clearing a sector.
- **Feats**: an earned feat now reads "UNLOCKED <upgrade>" instead of "UNLOCKS <upgrade>".
- **Wave label**: "S3  WAVE 12  ENDLESS" stays on one line instead of wrapping into the enemy
  count. The label now stretches from beside the score to the right edge and shrinks on narrow
  screens.
- **Upgrade list**: tapping the upgrade row pauses the run and lists every owned upgrade with its
  rarity, level and description. The X button, Escape or gamepad B closes it and resumes.

## 0.9: Modes, retention, unlocks and cosmetics

- **Daily Run** (main menu DAILY): one attempt per UTC day on a seed shared by everyone, flying
  Nova with no Lab, the full upgrade pool, no revives and no ad rerolls. Unlocks after 3 runs or
  a clear. Scores go to the daily Game Center leaderboard `ricomet.leaderboard.daily`.
- **Daily missions** (GOALS): three a day from 15 (kills, multi kills, mega kill, combo, waves,
  fast clears, bosses, runs, Sparks), paying 40-120 Shards. Progress adds up across runs; a
  revived or endless run only counts what's new. Finished missions show on the end screen.
- **Login streak**: a DAILY REWARD popup on the main menu, 7 days from 50 to 250 Shards, plus 15
  Prisms on day 7. Missing a day restarts it.
- **Feats unlock upgrades** (GOALS): Heavy, Overload, Overdrive, Mine Layer, Phase and Magnet
  start locked and are earned by beating the Prism, a 25 combo, a mega kill, beating the
  Serpent, clearing a run and finishing a Daily Run. Each pays 10-20 Prisms. Existing players
  get the feats their records already show.
- **Prisms**: premium currency, shown in violet next to Shards. From feats, the day 7 reward and
  three new Prism packs (100 / 300 / 650 at $1.99 / $4.99 / $9.99).
- **Style** (main menu STYLE): 20 comet skins and 19 dash trails in rows that scroll sideways.
  Basic one-color items (red, orange, yellow, green, blue, purple, pink, white) cost 1,000
  Shards; unique colors, pulsing skins and multi-color trails cost 60-500 Prisms. The menu comet
  previews what's equipped.
- **Main menu**: PLAY and DAILY on top; COMETS / STYLE / LAB / STORE; GOALS / SETTINGS / CREDITS
  / RANKS. The store adds a Prism pack row.
- **Profile schema 3**: Prisms, feats, cosmetics, missions, streak and Daily Run state. Cloud
  merge keeps feats and cosmetics from both devices, and a reward or Daily Run used on either
  stays used.
- Editor menu **Ricomet > Saves**: reset today's Daily Run and reward, unlock the Daily Run, add
  10,000 Shards, add Prisms.
- **Ricomet > Playtest > Record Bot Gameplay**: the bot aims visibly before each dash (aim line,
  focus ring, slow motion) and the debug line is hidden, for capturing clips. Watch Bot Play
  shows the aim too; [H] hides the debug line in any run. Automated playtests are unchanged.
- Since 0.8: Comet and Lab prices raised about 3x (everything costs about 33,000 Shards, so the
  14,000 pack no longer buys it all); menu footer under the home bar inset; tighter Shards
  padding; larger main menu buttons; no seam lines on button frames; recolored text gets a
  matching glow.

## 0.8: Store, ads and services

- **Store** (main menu STORE): Starter Pack (Volt + 600 Shards), Remove Ads, Comet Bundle (every
  comet, including future ones) and four Shard packs, with localized prices and Restore Purchases.
  Purchases are granted and saved before they're confirmed, once per transaction (Shard packs) or
  once ever (the rest), so crashes and restores never lose or double a purchase.
- **Rewarded ads** (always the player's choice): Revive once per run (one shield, enemies blown
  back, the wave or boss picks up where it was), Double Shards on the end screen, and a free
  reroll once per run in the upgrade picker. With Remove Ads they're free, no video.
- **Interstitials** only when leaving the end screen, never in the first 3 runs or first day, at
  most one per 3 runs and 3 minutes, and never after any purchase.
- **Cloud save**: the profile syncs to Unity Cloud Save after an anonymous sign-in. Local and cloud
  copies are merged so comets, purchases and Lab levels from either device are kept.
- **Game Center**: sign-in, best score leaderboard, six achievements, RANKS button on iOS.
- Every SDK is optional: Unity IAP, LevelPlay and Cloud Save each live in their own assembly
  under `Assets/Scripts/Services/` that compiles only when its package is installed. Without them
  the Editor and development builds use a test store and test ads. Setup: `Docs/Monetization.md`.
- Main menu: COMETS / LAB / STORE row; SETTINGS / CREDITS / RANKS (iOS) or QUIT (desktop).
- Profile schema 2 (purchases, transaction IDs, run and ad counters); 0.7 profiles upgrade.
- Tests: fulfillment, stable product IDs, ad rules, schema 2 migration, cloud merge, achievements.
- Services set up: IAP products, LevelPlay App Key and ad units (a rewarded unit per placement:
  Revive, Double Shards, Reroll; placements `Game_Over` and `Main_Menu`), Cloud Save and Game
  Center. `MonetizationConfig` moved to `Assets/Resources` so the game finds it. Game Center links
  to the Cloud Save account once Apple's GameKit plugin is installed.

## 0.7: Meta progression

- **Shards**: a permanent currency earned at the end of every run, shown line by line on the end
  screen: 1 per 1,000 score, 4 per wave cleared, 40 per boss, 1 per 5 leftover Sparks, and 100
  for clearing the run (kept if endless later ends in defeat). Keep Going pays only the new part.
- **Comets**: six ships, picked from COMETS on the main menu. Each starts with an upgrade and has
  a passive.
  - Nova (free): starts with Shockwave.
  - Volt (300): starts with Arc, kills refund more energy, 2 shields.
  - Ember (450): starts with Plasma Trail, trail lasts 0.6 s longer.
  - Glacier (600): starts with Barrier, +1 shield, 15% slower dashes.
  - Gemini (800): starts with Shatter and Seeker.
  - Void (1,200): landing pulls enemies within 5 units toward you, 2 shields.
- **Lab**: permanent upgrades bought with Shards: Spark Cache (+25 starting Sparks, 3 levels),
  Reroll Chip (+1 free reroll per sector, 2), Focus Lens (+20% focus, 2), Haggler (10% off shop
  prices, 2), Shard Lens (+10% Shards, 3), Capacitor (+0.05 kill refund, 2), Wider Choice
  (4 upgrade choices, 1) and Hull Plating (+1 max shield, 1).
- **Main menu**: Shards balance, COMETS and LAB buttons, the comet you're flying under the buttons.
  Settings, Credits and Quit share a row.
- **Profile save** (`profile` slot, `PlayerProfile`): Shards, lifetime Shards, unlocked and selected
  comet, Lab levels. Separate from the high-score save.
- Comet passives and Lab bonuses apply after upgrades, so upgrades that set a stat outright don't
  erase them. Shields never drop below 1.
- The bot playtest uses a fresh profile (Nova, no Lab) so balance results stay comparable.
- Fixes: upgrades bought in the shop (and a comet's starting upgrades) show in the HUD right
  away. Button labels have inner padding and shrink to fit instead of spilling out; card text in
  the comet, shop and upgrade screens keeps a margin from the frame and its glow.
- Tests: profile normalize and round trip, stable comet and Lab IDs, unlock and Lab purchase
  rules, Shard math, comet and Lab effects on stats, shop discount.

## 0.6: The full run

Part 1:
- **Runs are now multi-sector**: Sector 1 (Outskirts, Prism) then Sector 2 (Reactor, Serpent),
  each with its own arena color. Wave 1 of each sector shows a SECTOR banner.
- **Sparks**: enemies drop yellow Sparks (Drifter 1, Dart 2, Splitter/Turret 3, bosses 25).
  Dash through them; they get pulled in when you're close. Leftovers are collected when a boss
  dies. Counter in the HUD's top band.
- **Shop between sectors**: 3 upgrades priced by rarity (60 / 95 / 140 / 190), a shield repair
  (50), a reroll (30, +20 each time) and Continue. A strong Sector 1 (~200 Sparks) buys about
  two things. Game paused while shopping.
- **Paid picker rerolls**: after the free reroll, the upgrade picker can reroll for Sparks
  (30, +15 each time, resets each sector).
- **New enemies**: Turret (stationary, flashes then fires orbs; 2 hits) and Spike Mine (drifts,
  explodes when destroyed, damaging nearby enemies and a stopped comet).
- **Serpent** (Sector 2 boss): a 16-segment chain winding behind an armored head. Body segments
  break in one hit; the armored head is a bumper (glows white). With the body gone the head is
  exposed (4 dash hits, still ricochets you off). Calls in minions in every phase (Drifters and
  a Dart, then Mines and a Turret, then a mixed wave including a Splitter), fires orb spreads
  from the start, and adds orb rings once the head is exposed.
  It can't be skipped through: at most 4 segments break per burst (¾ s, any source), phase 1
  stops at half the body, and each phase change gives 1.2 s where the whole Serpent glows white
  and can't be hurt. Reaching the head takes at least 4 dashes.
- **6 new upgrades**: Greed (+25% Sparks), Magnet (longer pickup range), Heavy (+1 dash damage),
  Overload (lightning nova every 10 combo), Barrier (blocks one hit per wave), Mine Layer
  (drops a mine at each dash start).
- Boss code shared through `IBoss` / `BossEvents`, so the HUD, audio, tutorial and bot work with
  any boss.
- Tutorial hints for Sparks, the shop, Turrets, Spike Mines and the Serpent.
- Bot buys in the shop (repair if hurt, then the rarest affordable upgrade) and avoids stopping
  next to Spike Mines. `BotPlaytest` now plays the whole run (`BotClearsTheRun`).
- Save schema 4 tracks best sector.
- Tests for the shop, bot shopping, Sector 2, new upgrades and save migration.

- Serpent minions come faster in phase 1 (every 3.5s, first wave right after the intro).
- Serpent phase 3: the exposed head raises a spinning one-way shield ring (like the Prism's) and
  takes exactly 3 dash hits, whatever the dash damage; Arc, explosions and other effects don't
  hurt it. Health bar: body is the first two thirds, head the last third.

Part 2:
- **Sector 3 (Core)**, blue arena: the run is now three sectors.
- **New enemies**: Phantom (only solid 1.1s out of every 3: can only be hit, and only hurts
  you, while solid), Mender (keeps its distance and heals damaged enemies nearby every 3s),
  Hive (tough, releases up to 4 Drifters).
- **The Core** (final boss): a huge bumper in the middle of the arena, armored while its
  orbiting nodes live (4 / 5 / 6 nodes per phase, 2 hits each, they fire orbs). Destroy every
  node to expose it for 7 / 6 / 5 seconds and ricochet off it for damage before the nodes
  return. Sends out shockwave rings (flashes orange first) that hurt a stopped comet; dashing
  through is safe. Calls in minions. Each phase change shrinks the arena (to 86%, then 74%)
  with a 1.6s invulnerable window; no phase skipping. The arena opens back up when it dies.
- **5 evolutions** (Legendary, offered as soon as both parts are owned, always in the last
  card slot): Inferno Web (Plasma Trail + Rebound), Storm Core (Arc + Shatter), Meteor
  (Shockwave + Heavy), Lightspeed (Reserve + Overdrive), Fortress (Bulwark + Barrier).
  Cards say EVOLUTION and name the two upgrades they combine.
- Tutorial hints for Phantoms, Menders, Hives, the Core (nodes, exposed, rings) and evolutions.
- Bot ignores faded Phantoms and avoids the Core and its rings.
- Tests for evolutions, Core rules and Sector 3.

## 0.5: Look, sound and flow

- **Neon art**: 28 SVG shapes (comet, enemies, Prism, orb, shard, pip, shields, 12 upgrade
  icons, UI frames) generated by `Tools/generate_art.py` and exported as glowing PNG sprites.
  `NeonShape` shows the sprite (or falls back to the old line shape if art is missing).
- **Feel**: particle spark bursts, the grid ripples on kills, landings, hits and shockwaves,
  Splitters crack when damaged.
- **UI** rebuilt with uGUI and the Orbitron font (replaces the IMGUI debug overlay): HUD with
  shield icons, combo bar, wave info, boss health bar, owned upgrade icons, banners and popups;
  upgrade cards with icons; tutorial panel; end screen with build summary.
- **Pause menu** (button, Escape / Start, or app backgrounded on iOS): Resume, Settings,
  Restart, Main Menu.
- **Settings**: master / music / effects volume, haptics, reduce screen shake, reduce
  flashing (steady dimming instead of blinking), replay tutorial.
- **Main menu scene** with an attract-mode comet ricocheting through enemies in the
  background, Play / Settings / Credits / Quit (desktop), best score and version.
  Flow: Unity splash (with the MM's Gaming banner) → Main Menu → run → Retry / Menu.
- **Audio**: 21 synthesized placeholder sound effects and 3 synthwave loops (menu, game, boss)
  from `Tools/generate_audio.py`. Kill sounds rise in pitch with the combo; the music switches
  to the boss track at the WARNING.
- **iOS haptics**: light / medium / heavy taps via a small native plugin
  (`Assets/Plugins/iOS/RicometHaptics.mm`), respecting the Haptics setting.
- Core package 1.1.0: `AudioManager` works without an AudioMixer, `PlaySFXPitched`,
  `Haptics.Impact` with a native hook.
- Tests check every upgrade has an icon, every sound has a file, and the font is present.

**Fixes after first look:**
- All UI text uses the TextMeshPro Orbitron font assets, with a per-color glow material.
- Menu lists no longer overlap: rows now take their set height (they were all 100 units).
  Settings puts Replay Tutorial and Back side by side at the bottom.
- Settings opened from pause hides the pause menu instead of showing through it.
- HUD moved off the arena: the camera reserves a top band (shields, score, combo, wave,
  pause) and a bottom band (upgrade icons, boss bar), including the iPhone safe-area inset.

## 0.4: Playtest bot and tutorial

**Fixes after playtesting** (players and the bot all died inside the Prism):
- The Prism's shield is now one-way: it bounces dashes coming in, but you can always dash out.
  Before, the inside of the ring bounced you back in and trapped you with the core and beams.
- The Prism's core is a bumper: a dash that hits it deals damage and ricochets off, so you can
  never end a dash inside the core. Before, dashes passed through and could stop inside it,
  taking a hit every second because knockback doesn't move bosses.
- Safety net: a stopped comet overlapping the core is pushed out.
- The aim line and the bot both show and use the core ricochet. Boss tutorial hints explain it.

**Second playtest round** (bot reached phases 2-3 on all seeds, but every hit came while it
was stopped and out of energy):
- Dash hits on a boss refund 0.75 of a charge (and some Focus). Before, only kills refunded,
  so attacking the Prism drained your charges and stranded you as its attacks peaked.
- Prism phase 3 is more readable: 3 beams (was 4), orb rings of 10 every 4.5s (was 12 every
  3.5s), slightly slower shield. Phase 2 orbs every 5s (was 4.5s). Orb rings never fire while
  beams are up, so the attacks alternate.
- Bot: keeps a reserve charge for boss hits unless the landing is safe, values kills over the
  boss when low on energy, looks 1.2s ahead for beams, and checks each orb's whole path.
- Playtest reports log what caused each hit (beam, orb, which enemy) and the energy left.

**Third playtest round** (regression: the bot died in waves 1-4, every hit with under one
charge left): the previous change let the bot spend its last charge on a single kill, which
stranded it. The bot now predicts its energy after each dash (spend 1, plus kill and boss-hit
refunds) and only attacks if it will still have a full charge to escape with. It spends its
last charge only when staying put means getting hit, preferring an escape that also kills.
It also reacts to approaching enemies earlier.

**Fourth playtest round** (back to reaching the boss on every seed, but arriving with about
1 shield; 7 of 10 hits were Darts in waves 2-4, all while stranded under one charge):
- Clearing a wave repairs 1 shield ("SHIELD REPAIRED"), so early mistakes don't snowball
  into the boss.
- Recharge 2.5s → 2.0s per charge, and twice as fast while below one charge, so being
  stranded is a brief scare instead of a death sentence.
- Darts: longer warning (0.7s → 0.85s) and slower charge (17 → 15).
- Prism beam warning 1.1s → 1.3s.
- Bot: kills Darts first, and avoids landing in range of a Dart that's about to charge.
- Reports show shields left when the boss arrives.

**Result:** the bot clears Sector 1, Prism included, on all three playtest seeds (101, 202, 303).
`BotPlaytest` is now the balance gate: run it after any change to enemies, waves, upgrades or bosses.


- **Playtest bot** (`BotPilot`, `BotDirector`): simulates 216 possible dashes (72 directions
  x 3 powers, with wall bounces and shield ricochets) and picks the best by kills and boss hits
  minus landing danger (enemies, Dart charge lines, beams, orbs, boss core, inside the shield).
  Keeps a charge in reserve and escapes when stopping gets dangerous. Always picks a Rare or
  better upgrade when offered (rarest first).
- Watch it: Ricomet > Playtest > Watch Bot Play (loops runs), or press P during play.
- **Automated playtest** (Play Mode test `BotPlaytest`): the bot plays Sector 1 on seeds 101,
  202 and 303 at 3x speed, using a temporary save folder. Each run writes a Markdown report and
  a line in `Logs/Playtests/summary.csv`.
- **Tutorial overlay**: 15 hints from the first drag to the Prism boss (aim, dash, kill,
  energy, slow motion, wall bounce, stopping, combo, Darts, Splitters, upgrade picker, boss
  core, shield ricochet, beams, phases). Each completes when the player does it (or after a few
  seconds for explanations) and is saved so it never shows again. New-enemy, picker and boss
  hints interrupt the basics. Off while the bot plays.
- Reset the tutorial with T during play or Ricomet > Saves > Reset Tutorial.
- Comet input goes through `IAimSource`, so the player and the bot drive it the same way.
- `Logs/` is now git-ignored.

## 0.3: Sector 1 boss

- **Prism**, the Sector 1 boss, after wave 4 (with an upgrade pick first and a WARNING banner):
  - Crystal core: dash through it to damage it (it hurts if you stop on it).
  - Spinning shield ring with gaps. Dashes ricochet off solid segments for free (no wall
    bounce used); the aim line previews the deflection.
  - Sweeping laser beams with a thin telegraph first; orb rings; minion calls.
  - 3 phases (66% / 33%): more gaps but a faster, reversing shield, more beams, orbs, Darts
    and Splitters. Can't skip a phase in one hit; brief invulnerability between phases.
  - Dash deals 2 damage to bosses, Shockwave 1, other effects 0.5, with a short hit cooldown.
  - Defeat: big explosion, minions and orbs cleared, then Sector Clear.
- Dash obstacles: anything implementing `IDashObstacle` deflects dashes (used by the shield).
- Enemy projectiles: hurt the comet when stopped, smashed by dashes.
- HUD: boss health bar with phase ticks, phase banners.
- Save tracks bosses defeated (schema version 3).
- Tests for shield ricochet math, phase thresholds and boss damage.

- Stopping is less punishing: when a dash ends, a landing pulse knocks back and briefly stuns
  nearby enemies (stunned enemies can't move or hurt you). A Dart that is winding up or
  charging gets interrupted.
- Taking a hit blasts nearby enemies further away and stuns them longer.
- Post-dash grace period 0.12s → 0.2s.
- Wall bounce is now standard (1 bounce). Rebound adds +1 per stack.

## 0.2: Run loop

- Waves replace endless spawning. Sector 1 has 4 hand-made waves; clearing it offers endless
  generated waves. Spawns wait while the arena is full.
- Time bonus for clearing a wave under par.
- New enemy: Splitter (2 hits, bursts into 2 fast mini Drifters).
- Upgrade system: 12 upgrades with rarities and stacking (`UpgradeCatalog`), seeded offers,
  1 free reroll per sector. Comet numbers now come from `CometStats` (tuning + upgrades).
- Upgrade effects: Rebound, Seeker, Shockwave, Plasma Trail, Arc, Shatter, Reserve, Siphon,
  Clarity, Overdrive, Bulwark, Phase.
- Upgrade picker between waves (tap, gamepad or keyboard), game paused while picking.
- HUD: wave counter, enemies left, upgrades owned, wave banners, end screen with build
  summary, Sector Clear with Keep Going / New Run.
- Save tracks best wave and sectors cleared (schema version 2).
- Tests for upgrades, offers, stats and waves.

## 0.1: Gray-box prototype (M0)

- Working title set to **Ricomet**. Bundle ID `com.mmsgamingco.ricomet`, company MMs Gaming Co,
  landscape only.
- Prototype scene built from code (`Assets/Scenes/Prototype.unity`): arena, comet, endless
  spawner, IMGUI HUD.
- Comet: slingshot aim (touch, mouse, gamepad), dash, 3 charges with kill refunds, Focus-limited
  slow motion, 3 shields, swept dash hit detection, optional wall bounce.
- Enemies: Drifter and Dart, pooled with the Core `PrefabPool`.
- Score, combo multiplier, multi-kill bonus, combo milestones, best results saved locally.
- Feedback: hit stop, screen shake, burst effects, comet trail, neon bloom volume profile.
- Edit mode tests: seeded random, dash geometry, dash energy, focus, combo.
