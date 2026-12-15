# Ricomet

Unity 6 (6000.3) URP project, iOS first, landscape, Steam port later. Arcade-style roguelite
(working title Ricomet: ricochet + comet). Repository name: ArcadeStyleRoguelite.

## Layout

- `Packages/com.mmsgamingco.core/`: reusable boilerplate package (audio, preferences,
  scene loading, saves, cloud save, safe area, pooling). Use it instead of rewriting
  those systems. Keep game-specific code out of it.
- `Assets/Scripts/`: game code (namespace `Com.MMsGamingCo.Ricomet`).
- `Docs/GameDesign.md`: game design document. Check it before building features.
- `Docs/Prototype.md`: how to run and tune the current prototype.
- `Docs/Monetization.md`: store, ads, cloud save and Game Center setup.
- `Docs/Marketing.md`: marketing plan, footage capture and launch timeline.
- `Assets/Scripts/Services/`: optional SDK adapters (Unity IAP, LevelPlay, Cloud Save, GameKit), one
  assembly each, compiled only when the package is installed. Game code talks to `StoreService`,
  `AdsService` and `ProfileService`, never to an SDK.
- `Art/Vector/`: SVG source art. `Tools/generate_art.py` exports glowing PNGs to
  `Assets/Resources/Art/` (white, tinted in game). Edit the generator, then re-run it. SVGs edited
  by hand are listed in its `HAND_MADE` and exported as they are, never overwritten.
- `Tools/generate_audio.py`: placeholder sound effects and music, written to
  `Assets/Resources/Audio/`. Replace a WAV with a real sound of the same name.
- `Tools/make_trailer.py`: cuts `Marketing/Movie_*.mp4` clips into the trailers in `Marketing/`
  (64 s, 30 s, and 30 s vertical) on the beat of generated music, plus post clips for X
  (`Marketing/X/`) and vertical ones for TikTok and Shorts (`Marketing/Shorts/`). Edit its shot
  lists, then re-run. Post text: `Docs/XLaunchPosts.md`, `Docs/ShortFormPosts.md`.
- `Tools/generate_icon.py`: the 1024x1024 app icon, written to `Assets/Icons/AppIcon.png`.
- `Tools/make_screenshots.py`: App Store screenshots (iPhone 6.3", iPad 13") in
  `Marketing/AppStore/Screenshots/`. `make_trailer.py` also builds the App Previews and the X clips.
- `Tools/analyze_playtests.py`: reads a 50-run bot balance sweep (`BotBalanceSweep` PlayMode test,
  `Logs/Playtests/sweep-*.csv`) and reports whether the base game is too easy, too hard or about right.
- `Tools/make_key_art.py`: App Store header and search result images in `Marketing/AppStore/KeyArt/`.
- `Docs/AppStoreListing.md`: App Store text (name, subtitle, keywords, description) and checklist.
- `Docs/XLaunchPosts.md`: scheduled X posts for launch.
- `Docs/AppPrivacy.md`: App Store privacy label answers. `Marketing/Website/PrivacyPolicy.html` is the
  privacy policy for all MM's Gaming Co games; add each new game to its table and keep both in sync with the SDKs.
- `Assets/Resources/Fonts/`: Orbitron (SIL OFL, license file alongside).

## Runtime-built scenes

Scenes hold one bootstrap object (`MainMenuBootstrap`, `PrototypeBootstrap`); everything
else, including uGUI, is built from code. Build UI with `UIFactory` and `UITheme` (text is
TextMeshPro with the Orbitron SDF assets in `Resources/Fonts`), load art with `SpriteLibrary` /
`NeonShape`, play sounds with `GameAudio`. Decorative UI graphics must not be raycast targets,
so touches pass through to aiming. In-run HUD elements stay inside the `HudLayout` bands; the
camera keeps the arena between them.

## Versions and branches

- Day-to-day work happens on `Chad`.
- Versions start at 0.1; 1.0 is launch. When a version's batch of changes is done, create a
  snapshot branch `v<major>.<minor>` (e.g. `v0.2`) from `Chad` and push it. Minor fixes and
  tweaks stay on `Chad` and don't get a new branch.
- Bump `bundleVersion` in ProjectSettings when starting a version (0.2 → `0.2.0`).
- Note each version's changes in `Docs/Changelog.md`.

## Code style

Matches Morgan's existing projects (ZombCube). Follow it for all new code.

### Namespaces and files
- `Com.MMsGamingCo.<Project>` for game code, `Com.MMsGamingCo.Core` for the package.
- One public type per file, file named after the type.
- Blank line after the `namespace {` line and before its closing brace.
- Allman braces, 4-space indent. Short `if` bodies may skip braces on the next line;
  one-liners like `if (x == null) return;` are fine.

### Naming
- Types, methods, properties: `PascalCase`.
- Fields: `camelCase`, no prefix. Public fields are normal for inspector values.
  `[SerializeField] private` when other scripts shouldn't touch it.
- The only underscore field is the singleton `_instance`.
- Events: `public static event Action<T> somethingHappened;` (camelCase).
- Constants: `PascalCase` (`public const string ResourcePath = "LevelDatabase";`).
- Inspector UI references are named by role: `musicSlider`, `waveTxt`, `pauseScreen`.

### Unity patterns
- Managers: derive from `Singleton<T>` (Core). Override `Awake`, call `base.Awake()`, then
  `if (IsDuplicate) return;`. Hand-written singletons use:
  ```csharp
  private static GameManager _instance;
  public static GameManager Instance { get { return _instance; } }
  ```
- `[Tooltip("...")]` on inspector fields whose purpose isn't obvious; `[Header]` to group.
- Static helper classes for stateless systems (`PreferencesManager`, `SceneLoader`).
- ScriptableObject databases with `[CreateAssetMenu]`, loaded via `Resources.Load` behind a
  lazy `Instance` property, and a `ResourcePath` const.
- Stable string IDs for anything saved (cosmetics, upgrades, levels). Never rename or reorder
  shipped IDs; add new ones at the end.
- Save data: public fields with defaults, derive from `SaveDataBase`, upgrade old data in
  `Normalize()`, bump `CurrentSchemaVersion` when the format changes.
- Platform code goes in `#if (UNITY_IOS || UNITY_ANDROID)` style blocks.
- Subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- Use `this.gameObject` when destroying or persisting self.
- Pool anything spawned often (`PrefabPool`). Avoid `Find*` calls in `Update`.
- `#region` blocks in larger classes: `Fields/Variables`, `MonoBehaviour Methods`,
  `Public Methods`, `Private Methods`.

### Comments
- `/// <summary>` on public methods and non-obvious classes, one or two plain sentences.
- Inline comments explain why, not what. Short and plain.
- Error messages shown to players start with `Error: ` and are a full sentence.

### Tests
- NUnit edit mode tests in a `Tests` assembly. One-line comment at the top of the file saying
  what it checks. Test names are plain sentences in PascalCase (`DefaultIsAlwaysOwned`).
- Add tests for anything that touches saves, IDs or data migration.
