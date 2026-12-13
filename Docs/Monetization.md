# Ricomet Monetization and Services Setup (v0.8)

Everything runs without any SDK installed: the Editor and development builds use a **test
store** (purchases are free and instant) and **test ads** (a full-screen "TEST AD" card). Each
real SDK lives in its own assembly under `Assets/Scripts/Services/` that only compiles once its
package is installed, then takes over automatically. Nothing else in the game references an SDK.

| Piece | Game code | Real backend | Turns on when |
|---|---|---|---|
| Store | `StoreService`, `StoreCatalog`, `StoreFulfillment` | `Services/Iap/UnityIapStoreBackend` | In App Purchasing 5.x is installed |
| Ads | `AdsService`, `AdRules` | `Services/LevelPlay/LevelPlayAdsBackend` | Ads Mediation is installed **and** `MonetizationConfig` has an App Key |
| Cloud save | `ProfileService` (`PlayerProfile.Merge`) | `Services/Cloud/CloudProfileBackend` | Authentication 3.x and Cloud Save 3.x are installed |
| Game Center | `GameServices` (Unity Social API) | built in | iOS device builds |
| Game Center account link | `GameServices.signedIn` | `Services/GameCenter/GameCenterAccountLink` | Apple GameKit plugin and Authentication are installed |

## 1. Store (Unity IAP 5)

1. Package Manager > Unity Registry > **In App Purchasing** (5.x). Install.
2. App Store Connect > your app > In-App Purchases. Create these products with these exact IDs
   (never change them once live):

   | Product ID | Type | Price | Gives |
   |---|---|---|---|
   | `com.mmsgamingco.ricomet.starterpack` | Non-Consumable | $1.99 | Volt + 600 Shards |
   | `com.mmsgamingco.ricomet.removeads` | Non-Consumable | $3.99 | No interstitials, free ad rewards |
   | `com.mmsgamingco.ricomet.cometbundle` | Non-Consumable | $7.99 | Every comet, including future ones |
   | `com.mmsgamingco.ricomet.shards500` | Consumable | $0.99 | 500 Shards |
   | `com.mmsgamingco.ricomet.shards3000` | Consumable | $4.99 | 3,000 Shards |
   | `com.mmsgamingco.ricomet.shards6500` | Consumable | $9.99 | 6,500 Shards |
   | `com.mmsgamingco.ricomet.shards14000` | Consumable | $19.99 | 14,000 Shards |
   | `com.mmsgamingco.ricomet.prisms100` | Consumable | $1.99 | 100 Prisms (0.9) |
   | `com.mmsgamingco.ricomet.prisms300` | Consumable | $4.99 | 300 Prisms (0.9) |
   | `com.mmsgamingco.ricomet.prisms650` | Consumable | $9.99 | 650 Prisms (0.9) |

3. Test on a device with a Sandbox account (Settings > App Store > Sandbox Account).

How purchases are handled: `OnPurchasePending` > `StoreFulfillment.Grant` (once per transaction
for Shard packs, once ever for the others) > profile saved > only then `ConfirmPurchase`. A
crash in between re-delivers the purchase on the next launch instead of losing it. Any purchase
removes interstitials. **Restore Purchases** is on the Store screen (Apple requires one).

If the IAP assembly fails to compile after installing (CS0246), the package's assembly name may
differ from the ones listed in `Ricomet.Services.Iap.asmdef` (`UnityEngine.Purchasing`,
`Unity.Purchasing`); select the asmdef and add the right one under Assembly Definition References.

## 2. Ads (LevelPlay)

1. Package Manager > **Ads Mediation** (not "Ads IAP Mediation Adaptor", not "Advertisement
   Legacy"). Import the Mobile Dependency Resolver if asked, then switch the build target to iOS and
   resolve dependencies.
2. LevelPlay dashboard (platform.ironsrc.com): add the app, create a **Rewarded** and an
   **Interstitial** ad unit.
3. `Assets/Resources/MonetizationConfig.asset` (it must be in `Resources`) holds the App Key, a
   rewarded ad unit for each placement (Revive, Double Shards, Reroll; an empty one falls back to
   Revive), the interstitial unit, and the dashboard placement names (`Game_Over` for rewarded,
   `Main_Menu` for interstitials). These IDs ship inside the app, so they aren't secrets.
   LevelPlay runs in the Editor (as mock ads) only with the iOS or Android build target; with
   the Standalone target the Editor keeps the test ads.
4. Unity Ads as a network: its Organization Core ID and Game ID go in the LevelPlay dashboard
   (SDK Networks > Unity Ads), not in the project. The legacy "Unity Ads" service in Project
   Settings stays off.
5. iOS: SKAdNetwork IDs come from Ads Mediation > Network Manager / the LevelPlay docs.
   `Editor/IosPostBuild.cs` adds the App Tracking Transparency text and framework; the prompt
   (`Plugins/iOS/ATTRequester.mm`) is shown before LevelPlay starts.

Where ads appear (rewarded ones are always the player's choice):

- **Revive** (end screen, once per run): back with one shield, nearby enemies blown back.
- **Double Shards** (end screen): this run's Shards paid again.
- **Free Reroll** (upgrade picker, once per run, after the free rerolls are used).
- **Interstitial**: only when leaving the end screen (Play Again, New Run, Main Menu); never in
  the first 3 runs or first day, at most one per 3 runs and 3 minutes, never after any purchase.
- With **Remove Ads**, rewarded placements give the reward with no video.

Privacy consent (`AdConsent`, `ConsentPrompt`):

- Players in the EEA, UK and Switzerland are asked on the main menu, before ads start, whether
  ad partners may personalize ads. The region comes from the device's region setting or the App
  Store country (`Plugins/iOS/RicometRegion.mm`); if neither is known, the player is asked.
- LevelPlay waits for the answer, then gets `LevelPlayPrivacySettings.SetGDPRConsent` (consent
  regions) and `SetCCPA(true)` (anyone who declined, as "do not sell or share"). The tracking
  prompt only shows if personalized ads are allowed.
- Everyone can change the choice in Settings > Ad privacy. Changes apply to ads loaded afterwards.
- Test in the Editor with Ricomet > Privacy > Simulate EU Player and Reset Ad Consent.
- Settings > Delete my data deletes the cloud save and Unity account
  (`AuthenticationManager.DeleteAccount`), then the saves on the device, and reloads the menu.
  Nothing local is deleted if the cloud can't be reached.

## 3. Cloud save (Unity Gaming Services)

1. Link the project: Edit > Project Settings > Services > select the organization and create or
   link the project.
2. Package Manager: **Authentication** and **Cloud Save** (3.x).
3. Dashboard (cloud.unity.com) > Cloud Save: enable it for the environment.

The player signs in anonymously at launch. The cloud profile is merged into the local one
(`PlayerProfile.Merge`: newer Shards and selected comet win; comets, purchases and Lab levels
from both are kept), then changes upload about 5 seconds after they happen and when the app is
backgrounded. High scores (`PrototypeSave`) stay local for now. The bot playtest never syncs.

## 4. Game Center

1. App Store Connect > your app > Game Center: enable it, and create:
   - Leaderboard `ricomet.leaderboard.bestscore` (high score, integer).
   - Leaderboard `ricomet.leaderboard.daily` (0.9): a **recurring** leaderboard, high score,
     integer, resetting every day at 00:00 UTC (the Daily Run changes at UTC midnight).
   - Achievements `ricomet.achievement.prism`, `.serpent`, `.clearrun`, `.combo50`, `.combo100`,
     `.newcomet`.
2. In Xcode, add the Game Center capability to the generated project.

Sign-in happens at launch; the score and any achievements are sent at the end of each run. The
main menu shows **RANKS** on iOS (Quit on desktop).

### Linking Game Center to Cloud Save

With Game Center enabled as a sign-in method in the UGS dashboard (Player Authentication), the
cloud profile can follow the player's Game Center ID to a new device.
`Services/GameCenter/GameCenterAccountLink` does this once Apple's GameKit plugin is installed:

1. Get Apple's Unity plug-ins (github.com/apple/unityplugins). Build them with its
   `build.py` (needs a Mac with Xcode and npm), which produces `com.apple.unityplugin.core` and
   `com.apple.unityplugin.gamekit` tarballs.
2. Package Manager > + > Add package from tarball: Core first, then GameKit.

After Game Center signs in, the anonymous account is linked to it. If that Game Center ID
already has an account (another device), the game switches to it and merges the profiles.

## Testing checklist

- Editor: Store buys are free; each grants once. Test ads show a 2 s card; Skip gives no reward.
- Delete `profile.json` to test the first-3-runs and first-day interstitial rules (or edit
  `runsFinished`, `firstPlayTicks` in it).
- Editor menu **Ricomet > Saves**: Reset Today's Daily Run and Reward, Unlock Daily Run, Add 10,000
  Shards, Add 100 Prisms, for testing daily content without waiting a day.
- Device (sandbox): buy each product, kill the app during a purchase, relaunch: granted once.
  Restore on a fresh install: non-consumables come back, Shard packs don't.
