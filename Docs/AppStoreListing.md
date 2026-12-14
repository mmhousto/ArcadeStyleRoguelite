# Ricomet: App Store Listing

Everything to paste into App Store Connect for the 1.0 release, plus where the art comes from.
Character limits are Apple's; counts were checked when this was written.

## Product page header and search results

What people see in search: icon, name, subtitle, and the first screenshot (one landscape
screenshot fills the result) or the App Preview.

| Field | Text | Chars / limit |
|---|---|---|
| Name | `Ricomet: Ricochet Roguelite` | 27 / 30 |
| Subtitle | `One-Finger Neon Arcade Action` | 29 / 30 |
| Keywords | `dash,slingshot,bounce,comet,space,shooter,boss,offline,roguelike,combo,upgrade,retro,synthwave` | 94 / 100 |
| Primary category | Games, then Action | |
| Secondary category | Games, then Arcade | |
| Price | Free (In-App Purchases) | |

- The name and subtitle are the strongest search signals, so "Ricochet", "Roguelite", "Neon",
  "Arcade" and "Action" live there and aren't repeated in the keywords (Apple already combines
  them). Keywords: commas, no spaces.
- If you'd rather keep the name as just `Ricomet`, move `ricochet,roguelite` into the keywords
  and drop `upgrade,retro`.
- Icon: `Assets/Icons/AppIcon.png` (1024x1024). It goes in the build (Player Settings > Icon),
  not App Store Connect.

## Promotional Text (170)

Can be changed any time without a new build. Use it for launch news, then events and updates.

```
Drag, release, ricochet! Every kill refunds your dash, so a good chain keeps you flying. Build a wild run, beat 3 bosses and play a new Daily Run every day.
```

## Description (4000)

```
Drag. Release. Ricochet.

You are a comet of neon light. Drag anywhere to aim, let go, and smash through everything in your path. Every kill refunds your dash, so a good chain keeps you flying and a miss leaves you stranded in the middle of the swarm.

ONE FINGER, TOTAL CHAOS
• Drag anywhere to aim. Time slows while you line up the shot.
• Bounce off walls and ricochet off shields to chain kills.
• Multi kills, mega kills and combos that keep climbing.

BUILD SOMETHING RIDICULOUS
• Pick an upgrade after every wave: shockwaves, plasma trails, chain lightning, seeking dashes and more.
• Combine the right pairs into legendary evolutions.
• Spend Sparks in the shop between sectors.
• By the end of a good run, the screen is chaos you caused.

THREE SECTORS, THREE BOSSES
• Fight through eight enemy types across three sectors.
• Take down the Prism, the Serpent and the Core.
• Runs take 3 to 8 minutes: perfect for a coffee break.

KEEP COMING BACK
• A new Daily Run every day, on the same seed for everyone. One shot, one leaderboard.
• Daily missions and a 7-day login streak.
• Feats that unlock new upgrades.
• Six comets to unlock, each with its own style of play.
• Permanent upgrades in the Lab.
• 39 skins and trails for your comet.

PLAY YOUR WAY
• Game Center leaderboards and achievements.
• Progress saved to the cloud across your devices.
• Works offline.
• Haptics, screen shake and flashing settings.

Free to play. Ads are optional rewards you choose (revive, double Shards, a free reroll), plus an occasional ad between runs that you can remove with a one-time purchase. Optional in-app purchases include Shard and Prism packs, comet bundles and Remove Ads.
```

Before pasting, check every line is still true in the build you submit (number of comets,
skins and trails, ad rules, offline play, settings).

## What's New (first release)

```
Ricomet is here! Drag, release, ricochet. Thanks for playing; tell us what you think.
```

## Screenshots

Built by `python3 Tools/make_screenshots.py` into `Marketing/AppStore/Screenshots/`:

| Device slot in App Store Connect | Folder | Size |
|---|---|---|
| iPhone display | `iPhone/` | 2622 x 1206 (landscape) |
| iPad 13" display | `iPad/` | 2752 x 2064 (landscape) |

Upload all 8 in order (01 to 08). App Store Connect scales them down for smaller devices. The
first one is the hook: it's what shows in search results.

| # | Caption | Shows |
|---|---|---|
| 1 | Drag. Release. Ricochet. | A 7-kill Mega Kill |
| 2 | Every kill refunds your dash | A multi kill mid-chain |
| 3 | Build something ridiculous | A long bounce chain with plasma trail |
| 4 | Take down 3 bosses | The Prism's beams |
| 5 | Quick runs. Big combos. | The Serpent fight |
| 6 | Survive the Core | The final boss |
| 7 | A new Daily Run every day | GOALS: missions, unlocks, Daily Run |
| 8 | Unlock comets, skins and trails | STYLE |

To change a caption or frame, edit `SCREENSHOTS` in `Tools/make_screenshots.py` and re-run.

## Header and Search Result

Built by `python3 Tools/make_key_art.py` into `Marketing/AppStore/KeyArt/` (PNG, no transparency).
The comet, logo and tagline sit inside Apple's art safe area for each size; the rest is
decoration that may be cropped. Run with `--safe` to draw the safe area as a yellow box for checking.

| Slot | File | Size | Safe area |
|---|---|---|---|
| Product page header | `Header_3840x1646.png` | 3840 x 1646 (21:9) | 1646 x 661 at (1097, 493) |
| Search result | `SearchResult_3840x2560.png` | 3840 x 2560 (3:2) | 2168 x 1030 at (836, 765) |
| Either (one universal asset) | `Universal_5244x2950.png` | 5244 x 2950 (16:9) | 1402 x 962 at (1921, 660) |

Use the two separate files: the universal one has a smaller safe area, so its logo is smaller.
Check both in App Store Connect's preview before submitting. If you leave the search result
empty, the App Store shows your previews and screenshots there instead.

## App Previews

Built by `python3 Tools/make_trailer.py preview-iphone preview-ipad` into `Marketing/AppStore/`:

| Slot | File | Spec |
|---|---|---|
| iPhone 6.9" | `Preview_iPhone.mp4` | 1920 x 886, 30 fps, 29.5 s, H.264 ~11 Mbps, stereo AAC |
| iPad 13" | `Preview_iPad.mp4` | 1600 x 1200, 30 fps, 29.5 s, H.264 ~11 Mbps, stereo AAC |

- Only in-game footage with text over it: no title cards, end card or "coming soon", since
  Apple wants previews to show the app itself.
- After uploading, set the poster frame to a frame with action (the opening Mega Kill).
- The preview autoplays muted in search results, so the first 3 seconds carry it.

## Also needed before submitting

- [ ] **Version 1.0**: bump `bundleVersion` to `1.0.0`, upload the build, and create version
      1.0 in App Store Connect (cut the `v1.0` branch when it ships).
- [ ] **In-App Purchases**: first-time IAPs must be submitted with the app version. Add each one
      (Starter Pack, Remove Ads, Comet Bundle, 4 Shard packs, 3 Prism packs) to the 1.0
      submission, each with a review screenshot. The Paid Apps Agreement must be active.
- [ ] **Game Center**: enable it on the version and add the two leaderboards and six
      achievements to it.
- [ ] **App Privacy**: answers in `Docs/AppPrivacy.md`.
- [ ] **Age rating** questionnaire (expect cartoon or fantasy violence, infrequent/mild).
- [ ] **URLs**: Support URL and Privacy Policy URL (`https://mms-gaming.com/PrivacyPolicy.html`,
      from `Marketing/Website/PrivacyPolicy.html`).
      A Marketing URL is optional.
- [ ] **Copyright**: `2026 MM's Gaming Community LLC` (the legal owner; MM's Gaming Co is the brand).
- [ ] **App Review notes**: say runs are short, ads are rewarded or between runs, and Game
      Center sign-in is optional.
- [ ] **Release option**: "Manually release this version", so you choose the launch moment
      after approval.

## Timeline to launch this year

- Submit as early as possible. Review usually takes a day or two, but late December is slower,
  and a rejection costs another round.
- Leave a few days' buffer before the date you announce on X.
- After approval, release manually on launch day and switch the posts to "out now".

## Featuring nomination

`Marketing/AppStore/Nominations.csv` is the App Launch nomination for App Store Connect > Apps >
Featuring > Nominations > Import. It follows Apple's template layout (field names in row 1, hints in
row 2, data from row 5). Before uploading:

- Replace `APPLE_ID` with the app's Apple ID (App Information > General Information).
- Set the publish dates to the real release window. Submit at least 3 weeks before the start date.
- Download Apple's template from the import dialog and check its headers match row 1. If they
  differ, paste row 5 into Apple's template instead, since any column change fails the import.
- CSV nominations are submitted on upload, so check the text first; they can't be saved as drafts.
