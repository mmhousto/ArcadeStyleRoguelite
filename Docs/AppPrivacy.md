# Ricomet: App Privacy answers

What to enter in App Store Connect > Ricomet > App Privacy. Based on what the build includes:
Unity LevelPlay 9.8 with the Unity Ads adapter, Unity Authentication and Cloud Save, Unity IAP,
Game Center, and Unity engine diagnostics (Project Settings > Services > Diagnostics is on).
Update this file if an SDK or ad network is added.

## URLs

| Field | Value |
|---|---|
| Privacy Policy URL (required) | `https://mms-gaming.com/PrivacyPolicy.html` (upload `Marketing/Website/PrivacyPolicy.html` there) |
| User Privacy Choices URL (optional) | `https://mms-gaming.com/PrivacyPolicy.html#ads` |

The User Privacy Choices URL is "a publicly accessible URL where users can learn more about their
privacy choices for your app and how to manage them". Unity doesn't publish a page meant for this
field. Its player request page (`https://unity.com/data-request`) only covers Unity's own data, and
Unity says requests have to start from the privacy icon inside an ad. Point the field at our own
policy's choices section, which covers ATT, Apple's ad settings, Unity's in-ad controls and how to
email us. It links to Unity's page too.

## Data collection

**Do you or your third-party partners collect data from this app?** Yes.

Select these data types, then answer for each one:

| Category | Data type | Who collects it | Purposes | Linked to user? | Used for tracking? |
|---|---|---|---|---|---|
| Identifiers | User ID | Unity Authentication player ID, linked Game Center player ID | App Functionality | Yes | No |
| Identifiers | Device ID | LevelPlay, Unity Ads (IDFA when ATT is allowed, IDFV) | Third-Party Advertising, Analytics | Yes | **Yes** |
| Purchases | Purchase History | Unity IAP receipts, purchases saved in Cloud Save; Unity Ads | App Functionality, Third-Party Advertising, Analytics | Yes | No |
| Location | Coarse Location | Unity Ads (country from IP address) | Third-Party Advertising, Analytics | No | No |
| User Content | Gameplay Content | Cloud Save (progress, unlocks, settings) | App Functionality | Yes | No |
| Usage Data | Product Interaction | LevelPlay, Unity Ads (ad views and taps) | Third-Party Advertising, Analytics | Yes | No |
| Usage Data | Advertising Data | LevelPlay, Unity Ads (ads shown) | Third-Party Advertising, Analytics | Yes | No |
| Diagnostics | Crash Data | Unity engine diagnostics | App Functionality, Analytics | No | No |
| Diagnostics | Performance Data | LevelPlay, Unity Ads, Unity engine diagnostics | App Functionality, Third-Party Advertising, Analytics | Yes | No |
| Other Data | Other Data Types | Unity Ads (device model, OS, language, screen size) | App Functionality, Third-Party Advertising, Analytics | Yes | No |

Leave everything else unselected: Contact Info, Health and Fitness, Financial Info (Apple handles
payment), Precise Location, Sensitive Info, Contacts, Emails or Text Messages, Photos or Videos,
Audio, Customer Support, Other User Content, Browsing History, Search History,
Other Usage Data, Other Diagnostic Data, Body.

### Why these answers

- **Tracking.** The game shows the ATT prompt and ad networks receive the IDFA when it's allowed,
  so Device ID is used for tracking. Because the app tracks, it must keep the ATT prompt
  (`Plugins/iOS/ATTRequester.mm`) and the `NSUserTrackingUsageDescription` text.
- **Unity and LevelPlay's own tables disagree with each other** (the LevelPlay page doesn't list
  location, Unity Ads lists coarse location from IP; versions differ). These answers take the more
  cautious option for each row. Declaring something a partner might collect is allowed; leaving out
  something it does collect is what gets apps rejected or reported.
- **Game Center** scores and achievements are collected by Apple, not by us, so they aren't
  declared. The Game Center player ID we link to the Unity player ID is covered by User ID.
- **Linked to user** means the data is tied to an identity (the player ID or IDFA). The ad data
  rows are linked because Unity Ads ties them to the device identifiers.

## Before submitting

- [ ] Upload `Marketing/Website/PrivacyPolicy.html` to `https://mms-gaming.com/PrivacyPolicy.html`.
- [ ] Check the label preview in App Store Connect: it should show "Data Used to Track You"
      (Identifiers), "Data Linked to You" and "Data Not Linked to You".
- [ ] Re-check against Unity's current pages for the SDK versions you ship:
      [LevelPlay iOS questionnaire](https://docs.unity.com/en-us/grow/levelplay/sdk/ios/apple-privacy-questionnaire),
      [Unity Ads survey](https://docs.unity.com/en-us/grow/ads/privacy/apple-privacy-survey),
      [UGS data disclosures](https://docs.unity.com/en-us/services/data-safety-requirements).
- [ ] GDPR consent (EU/UK) is still not set up (see `Docs/Monetization.md`). Ads in the EU need a
      consent prompt before personalized ads, for example Google UMP or LevelPlay's consent API.
- [ ] Players currently can't delete their cloud data from inside the game; requests go by email.
      A "Delete cloud data" button in Settings would make those requests easy to handle, using
      `AuthenticationManager.DeleteAccount()` in the Core package.
