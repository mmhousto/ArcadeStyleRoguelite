# Ricomet: Marketing Plan

How to build an audience before 1.0 so launch day has people waiting for it. Written for a solo
developer with little or no ad budget: almost everything here costs only time.

---

## 1. Goals

| By | Target |
|---|---|
| Public beta opens | 300 people on the mailing list / Discord, 1 clip over 10k views |
| App Store pre-order goes live | 1,000 followers across channels, 500 TestFlight testers |
| Launch day | 3,000+ pre-orders, 20+ ratings in week one, 1 press or creator feature |
| Steam page (M6) | 5,000 wishlists before the Steam release |

Numbers are a guide. What matters is the trend: each month should be bigger than the last.

## 2. Positioning

- **One line:** *Drag. Release. Ricochet through everything.*
- **Short pitch:** You're a neon comet. Every kill gives some dash back, so a good chain keeps you
  flying and a miss leaves you stranded. Pick upgrades between waves until the screen is chaos
  you caused. Runs take 3-8 minutes.
- **Hooks to show in the first 2 seconds of every clip:** the slow-motion aim line, one dash
  killing a whole line of enemies, a wall-bounce combo, a boss going down.
- **Audience:** mobile players who like short, skillful runs (arcade, roguelite, "one more go"),
  and on Steam, fans of compact action roguelites.
- **Differentiators:** one-finger slingshot control; kills refund energy (risk-reward every
  dash); real bosses; free with ads only when you choose them; a daily seed everyone shares.

## 3. Footage capture

Clean footage is the base of everything else. Capture once, cut many times.

### 3.1 Recording setup

- **Unity Recorder** (Package Manager: `com.unity.recorder`). Movie recorder, H.264 MP4,
  1920x1080 at 60 fps, Game view set to 1920x1080. Record audio too.
- **Vertical clips** (TikTok, Shorts, Reels): keep 16:9 gameplay in the middle of a 1080x1920
  frame with a caption above and the logo or a hook line below. Don't crop the arena; the bounces
  are the point.
- **On device:** iPhone screen recording (Control Center) for "real phone" clips. Turn on
  Do Not Disturb. A second phone filming your thumb on the screen sells the one-finger control.
- **Ricomet > Playtest > Record Bot Gameplay** (0.9 and later): the bot plays, aims visibly
  before every dash (aim line, focus ring, slow motion), the debug line is hidden, and runs loop.
  Leave it recording and pull the best moments. In any run, **[H]** hides the debug line.
- Use **Ricomet > Saves > Add 10,000 Shards / Add 100 Prisms** to show off comets, skins and
  trails without grinding.

### 3.2 Version history clips ("how it started vs how it's going")

Each version has a snapshot branch. Open old versions in a **separate folder** so the main
project's Library isn't re-imported:

```bash
git clone --branch v0.1 https://github.com/mmhousto/ArcadeStyleRoguelite.git Ricomet-v0.1
```

Open that folder in Unity Hub, record, then close it. Don't commit to snapshot branches. Get
10-20 seconds per version, framed the same way each time so they cut together.

| Version | What to capture | Who plays |
|---|---|---|
| 0.1 Gray box | Gray shapes, first drag-and-release, a dash through a line of enemies | You |
| 0.2 Run loop | Waves, the upgrade pick, combo text | You |
| 0.3 Prism boss | The WARNING banner and the Prism fight | You |
| 0.4 Bot and tutorial | The bot clearing waves on its own (great "I taught a bot to play my game" clip) | Watch Bot |
| 0.5 Look and sound | The big jump: neon art, bloom, particles, music. Before/after with 0.4 | Watch Bot or you |
| 0.6 Full run | Sparks, the shop, the Serpent, Sector 3 and the Core | Watch Bot or you |
| 0.7 Meta | COMETS and LAB menus, buying a comet | You |
| 0.8 Store and services | End screen, revive, Game Center leaderboard | You |
| 0.9 Daily and cosmetics | Daily Run, GOALS, skins and trails scrolling, the day 7 reward | Record Bot Gameplay + you |

Bots before 0.9 don't show their aim line; play those yourself if you want it in the shot.

### 3.3 Shot list for the current build

- 5 "perfect dash" moments: one dash, 4+ kills, slow-mo aim first.
- Wall-bounce chain with the combo counter climbing.
- Each boss: intro banner, mid-fight, the kill.
- A late-run build where the screen is full of effects (evolutions, trails, shockwaves).
- A close loss: one shield left, a miss, stranded in the swarm.
- Menus: comet select, Style rows scrolling, daily reward popup.
- 10 clean screenshots per arena color (pause Time.timeScale, hide HUD if needed).

## 4. Assets to make

| Asset | Notes | When |
|---|---|---|
| Logo and key art | Neon comet + wordmark, works small (icon) and wide (banner) | Phase 1 |
| App icon A/B options | Test 2-3 with Product Page Optimization after launch | Phase 1 |
| Release trailer | `Marketing/Ricomet_Trailer.mp4` (64 s, from the 0.9 clips), built by `python3 Tools/make_trailer.py`. Edit `SHOTS` to re-cut; change the end card to "Pre-order on the App Store" when that's live | Done (0.9) |
| 30 s trailer | `Marketing/Ricomet_Trailer_30s.mp4` (1920x1080) and `Ricomet_Trailer_Vertical.mp4` (1080x1920, logo above the footage, call to action below) from the same tool | Done (0.9) |
| App icon | `Assets/Icons/AppIcon.png`, 1024x1024, from `python3 Tools/generate_icon.py` | Done (0.9) |
| App Store preview video | Up to 30 s, real in-game footage, landscape | Phase 3 |
| App Store screenshots | 6-8, each with one short caption: "One finger. Total chaos." | Phase 3 |
| Press kit | Fact sheet, description, trailer, logo, 10 screenshots, GIFs, contact | Phase 2 |
| Landing page | On mms-gaming.com: trailer, email sign-up, Discord, store links | Phase 1 |
| GIFs | 3-5 s loops for X/Bluesky/Reddit and the press kit | Ongoing |

## 5. Channels

- **TikTok, YouTube Shorts, Instagram Reels** (main channel): 3-5 short vertical clips a week.
  Same clip posted to all three. Hook text on screen in the first second.
- **X and Bluesky:** GIFs and progress posts. Join #screenshotsaturday and #IndieDev. Reply to
  other devs; it grows faster than posting alone.
- **Reddit:** r/IndieDev, r/indiegames, r/roguelites, r/iosgaming, r/AndroidGaming (later),
  r/Unity3D (tech/feel posts), r/gamedev (Feedback Friday threads). Read each sub's self-promo
  rules; post as a developer sharing progress, not an ad. One good post a week, not every sub on
  the same day.
- **Discord:** one small server: announcements, beta-feedback, daily-run scores, clips. It's
  where TestFlight testers and early fans live.
- **Mailing list:** sign-up on the landing page. Email only for big moments (beta, pre-order,
  launch).
- **YouTube devlog** (optional, monthly): "I made a roguelite where..." long-form, cut from the
  version history clips.
- **Press and creators:** a short personal email to mobile game sites and YouTubers who cover
  iOS roguelites, with the trailer and a TestFlight link or promo code. game.press for the press
  kit, Keymailer for Steam keys later.
- **Apple:** submit a featuring nomination in App Store Connect (Featuring Nominations) at least
  3 months before launch, and again for big updates. Use In-App Events for the Daily Run and
  seasons after launch.

## 6. Content pillars

Rotate these so the feed isn't the same clip every day.

1. **Satisfying dashes:** the best ricochets and multi-kills. Most posts.
2. **Then vs now:** version history side by side (0.1 gray box → today).
3. **Builds:** "This upgrade combo broke my game" with the upgrades named on screen.
4. **Bosses:** reveal each boss in its own post.
5. **Behind the scenes:** the playtest bot, the art generator, tuning a feature. Devs and
   r/gamedev love these.
6. **Community:** daily-run leaderboard winners, player clips, polls ("which trail next?").

## 7. Timeline

**Launch is set for Monday, January 4, 2027** (App Store featuring nomination submitted for Jan 4 -
Feb 4). The day-by-day posts are in `Docs/XLaunchPosts.md` and `Docs/ShortFormPosts.md`. The phases
below were written for a spring launch; the beta now runs on TestFlight until Jan 4, and pre-orders
and soft launch are skipped.

### Phase 1: Foundations (now - mid January 2027)

- Finish the name check (App Store search and trademark) before spending on art with the name.
- Claim the @ handle on TikTok, YouTube, Instagram, X, Bluesky, Reddit, Discord.
- Capture the version history clips (3.2) and the current shot list (3.3).
- Landing page with email sign-up and Discord invite.
- Post the first "then vs now" clip. Start posting 3 times a week.

### Phase 2: Public beta (mid January - March 2027)

- TestFlight public link (up to 10,000 testers). Share it on Discord, Reddit and the mailing
  list. Ask testers for daily-run scores and clips.
- Press kit up. Featuring nomination submitted to Apple.
- Weekly: 3-5 short clips, 1 Reddit post, #screenshotsaturday, 1 Discord update.
- Soft launch (M4) in one or two smaller App Store regions if planned: tune retention and ads.

### Phase 3: Pre-order (6-8 weeks before launch)

- App Store pre-order on (pre-orders can be open for up to 180 days before release; shorter keeps
  the excitement up). Every post ends with "Pre-order free on the App Store".
- Release the 30 s trailer. Email the list.
- Email 20-40 press sites and creators with the trailer and a TestFlight link.
- Countdown content: one boss, comet or feature reveal per week.

### Phase 4: Launch week

- Launch on a Tuesday-Thursday so press and Apple editors are around.
- Day 0: trailer re-post everywhere, email the list, Discord announcement, Reddit launch post in
  r/iosgaming and r/IndieDev, ask beta testers for ratings and reviews.
- Days 1-7: post a clip a day, answer every review and comment, share player clips.
- Turn on the in-game review prompt after a good run (a win or a new best), not after a loss.

### Phase 5: After launch

- Monthly updates with a named feature (new comet, boss, mode) and an App Store In-App Event.
- Weekly daily-run winner shout-outs.
- Steam page goes up as soon as the port starts (M6) so wishlists collect early. Aim for a
  demo in a Steam Next Fest.

## 8. Weekly cadence (from Phase 1)

| Day | Post |
|---|---|
| Mon | Short clip (satisfying dash) |
| Wed | Short clip (build, boss or then-vs-now) + Discord update |
| Fri | Reddit post (progress or Feedback Friday) |
| Sat | #screenshotsaturday GIF on X/Bluesky |
| Any | Reply to comments; repost good player clips |

Batch it: one recording session and one editing session a week makes all of it.

## 9. App Store page (ASO)

- **Name:** Ricomet (30 chars max). **Subtitle** (30): e.g. "Neon Ricochet Roguelite".
- **Keywords** (100 chars, no spaces after commas, don't repeat words in the name): arcade,
  roguelite, dash, neon, slingshot, bounce, action, boss, offline, one finger.
- First screenshot and preview video carry the hook; most people never scroll.
- Localize the page (name, subtitle, screenshots captions) for the top 5-10 markets later.

## 10. Measure

Track weekly in one sheet: followers per channel, best clip views, Discord members, mailing
list size, TestFlight installs, pre-orders, and where people came from (use a separate link per
channel). Drop what doesn't move the numbers after a month; double down on what does.

## 11. Budget

The plan works at $0. If money is available, in order: a trailer editor or composer polish
pass, Apple Search Ads on the game's own name and close keywords at launch, then small creator
sponsorships for mobile roguelite channels.

## 12. Game features that help marketing

- **Share button on the end screen** (score, comet, seed) and the Daily Run seed make "beat my
  score" posts easy.
- **Photo mode or replay capture** (later): ReplayKit on iOS lets players record their own runs.
- **Review prompt** after a win or new best (StoreKit `requestReview`).
- **Named Daily Run seeds** and seasonal skins give posts a reason to exist each week.
