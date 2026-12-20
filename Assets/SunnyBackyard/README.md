# Sunny Backyard — first playable prototype

A cozy, PowerWash-flavoured VR trash-sorting prototype for the Feel the Math Unity/PICO project.
It is **additive**: it lives in its own scene (`Assets/SunnyBackyard/Scenes/SunnyBackyard.unity`)
and builds as a separate Android app (`com.bofadesium.sunnybackyard`, version `0.1.0`). The
existing Feel the Math lesson, scene (`Assets/FeelTheMath/Scenes/FeelTheMath.unity`) and APK
(`com.bofadesium.feelthemath`, `0.3.1`) are not replaced.

## Demo video

`Builds/SunnyBackyardDemo.mp4` — a 39-second, 1920×1080 walkthrough of the loop, the QA scenario,
and the build/test evidence. It is a **stylized explainer, not captured emulator/VR footage**:
the PICO Emulator was not running in this environment, so no gameplay was recorded. On-screen
copy says so explicitly.

## The loop

- 15 items: 5 Recycle, 5 Compost, 5 Landfill (including greasy pizza box → Compost, clean can → Recycle,
  broken styrofoam cup → Landfill, broken glass → Landfill, chip bag → Landfill, battery → Landfill,
  greasy napkin → Landfill, dry cereal box → Recycle).
- Three bins: blue Recycle, green Compost, gray Landfill. Each has a 0.8 m-class drop volume and a
  label/icon sign; validation is custom (category + drop overlap), not socket auto-accept.
- Grab with either hand (XR direct interactor), carry, release. Correct sort: two-note chime, crisp
  haptic, `+1` popup, bin flash, progress +1/15. Wrong bin: gentle buzz, haptic, coral flash, red
  bin pulse, upward eject, no progress; after two wrong attempts a hint arrow appears.
- No timer, no fail state. 15/15 triggers the completion panel with Play Again/Reset. Reset restores
  all items and progress.

## Build

From the project root (`C:/repos/feel-the-math`):

```bash
unity build "C:/repos/feel-the-math" \
  --target Android \
  --execute-method SunnyBackyard.EditorTools.SunnyBackyardBuilder.BuildApk \
  --output Builds/SunnyBackyard.apk \
  --android-export-type apk \
  --allow-dirty-build \
  --log-file Logs/sunnybackyard-build.log
```

The builder creates the additive scene from the PICO template (preserving the XR Origin/camera),
adds the `SunnyBackyardGame` component, registers the scene for PlayMode tests, builds only that
scene with the separate bundle id, and restores the Feel the Math player settings afterward.

Latest build:

- APK: `Builds/SunnyBackyard.apk`
- Size: `54,331,437` bytes
- SHA-256: `20889047b5208e557c6a85c0fd8b005fcaa73f3d644bdb1c5e24ea9f6654efb7`
- Build log: `Logs/sunnybackyard-build.log`
- Result: `Build Succeeded ... 0 errors`

## Tests

```bash
# 91 EditMode tests (87 Feel the Math + 4 Sunny Backyard rules)
unity test "C:/repos/feel-the-math" --mode EditMode --output Logs/final-editmode.xml --report-format nunit

# 2 PlayMode tests: bin/spawn balance + the built-in QA scenario (wrong bins, eject, 15/15,
# 93.3% checkpoint, reset, Play Again/replay)
unity test "C:/repos/feel-the-math" --mode PlayMode --output Logs/final-playmode.xml --report-format nunit
```

Latest results: EditMode `91/91 passed`; PlayMode `2/2 passed`.

The PlayMode QA scenario drives the real release/validation path through `TrashItem.SimulateRelease()`
(the XR-free equivalent of a release) and asserts:

- wrong-bin trials (`pizza_box`→Recycle, `can`→Compost, `styrofoam_cup`→Compost,
  `battery`→Recycle) add no progress and eject upward;
- an outside drop adds no progress and is not collected;
- 15 correct sorts reach 15/15 and completion, with a 93.3% checkpoint after 14;
- reset returns to 0/15 with no collected items; Play Again/replay reaches 100 again.

## Controls / setup

- XR direct interactors on both hands (trigger to grab/release). No throwing in this MVP.
- Smooth thumbstick move and snap-turn providers are attached to the XR Origin. The spawn yard is
  compact (items within ~3 m) so it is also reachable from the origin before locomotion is tuned.
- World-space canvas only for the progress board and completion/start signs; no screen-space
  gameplay overlay.
- Procedural audio/haptics are generated at runtime; no external art/audio assets are required.

## QA status (AC-01–AC-15)

Automated evidence is in `Logs/final-editmode.xml`, `Logs/final-playmode.xml`,
`Logs/sunnybackyard-build.log`, and the build/APK above. The PICO Emulator is **not running** in
this environment (`pico-cli emulator input status` → `ECONNREFUSED 127.0.0.1:20178`), and `adb`
is not on PATH, so device/emulator install, launch, haptics, audio perception, performance and
screen-recording evidence cannot be produced here.

| ID | Status | Note |
|---|---|---|
| AC-01 build/launch | PARTIAL | APK builds; install/launch in PICO Emulator blocked (emulator not running). |
| AC-02 level contents | PASS (automated) | 3 bins, 15 items, 5/5/5 categories, no spawn inside a bin volume. |
| AC-03 grab/carry | PARTIAL | Release/validation and 15-item run pass; actual XR grab/two-hand carry needs a device. |
| AC-04 correct sorting | PASS (automated) | QA completes 15/15, 93.3% checkpoint, completion panel. |
| AC-05 wrong-bin rejection | PASS (automated) | Four wrong-bin trials: no progress, upward eject, not collected. |
| AC-06 edge cases | PASS (automated) | Key edge-case categories asserted; QA sorts all 15 correctly. |
| AC-07 progress math | PASS (automated) | 0/6.7/93.3/100 and reset-to-0 asserted. |
| AC-08 feedback timing | PARTIAL | Audio/haptic event logs include timestamps and payloads; timing capture needs emulator/device. |
| AC-09 eject physics | PASS (automated) | QA asserts a visible upward rise before falling and no collection. |
| AC-10 reset/replay | PASS (automated) | QA resets mid/after completion, asserts 0/15, then replays to 100. |
| AC-11 comfort/accessibility | PARTIAL | Smooth move + snap-turn providers added and asserted; labels/icons/color+icon coding present; comfort/height/reach needs device. |
| AC-12 stability/performance | BLOCKED | Needs a 60 s emulator/device run and frame timing; not possible without emulator. |
| AC-13 audio | PARTIAL | Procedural clips and event logs exist; audible/non-clipping check needs emulator. |
| AC-14 haptics | PARTIAL | Haptic payloads/logs emitted; physical/emulator vibration and event log capture need device. |
| AC-15 evidence | PARTIAL | Build/hash/test evidence present; emulator log/recording/device event logs missing. |

Overall: **prototype build and automated logic are green; full QA sign-off requires the PICO
Emulator/device**. The next step is to start the PICO Emulator, install
`Builds/SunnyBackyard.apk`, run the suggested QA sequence, and attach the emulator log/recording.