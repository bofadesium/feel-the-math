# Sunny Backyard — first playable prototype

A cozy, PowerWash-flavoured VR trash-sorting prototype for the Feel the Math Unity/PICO project.
It is **additive**: it lives in its own scene (`Assets/SunnyBackyard/Scenes/SunnyBackyard.unity`)
and builds as a separate Android app (`com.bofadesium.sunnybackyard`, version `0.1.0`). The
existing Feel the Math lesson, scene (`Assets/FeelTheMath/Scenes/FeelTheMath.unity`) and APK
(`com.bofadesium.feelthemath`, `0.3.1`) are not replaced.

## Demo video

`Builds/SunnyBackyardDemo.mp4` — a 39-second, 1920×1080 walkthrough of the loop, the QA scenario,
and the build/test evidence. It is a **stylized explainer, not captured emulator/VR gameplay**:
the MP4 is a motion-graphics walkthrough. QA has since launched the APK on PICO Emulator 6.3.1
(`Walkitecture_Test`, emulator-5554) and observed ~60 FPS with no crash/ANR, but the video itself
is not that recording. On-screen copy says so explicitly.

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
- Size: `54,332,121` bytes
- SHA-256: `444d340e621570e589f662984b63e78364fd64b33a97215a48b2c16ea00e4a69`
- Build log: `Logs/sunnybackyard-build.log`
- Result: `Build Succeeded ... 0 errors`

## Tests

```bash
# 91 EditMode tests (87 Feel the Math + 4 Sunny Backyard rules)
unity test "C:/repos/feel-the-math" --mode EditMode --output Logs/final-editmode.xml --report-format nunit

# 3 PlayMode tests: bin/spawn balance, hard spawn-layout rules (0.80 m min pair,
# 1.00 m min bin clearance, walkway clear), and the built-in QA scenario (wrong bins,
# eject velocity/rise, 15/15, 93.3% checkpoint, reset, Play Again/replay)
unity test "C:/repos/feel-the-math" --mode PlayMode --output Logs/final-playmode.xml --report-format nunit
```

Latest results: EditMode `91/91 passed`; PlayMode `3/3 passed`.

The PlayMode QA scenario drives the real release/validation path through `TrashItem.SimulateRelease()`
(the XR-free equivalent of a release) and asserts:

- wrong-bin trials (`pizza_box`→Recycle, `can`→Compost, `styrofoam_cup`→Compost,
  `battery`→Recycle) add no progress, eject at 1.8–2.2 m/s upward with ≤0.35 m/s sideways,
  rise >0.05 m, and are not collected;
- an outside drop adds no progress and is not collected;
- 15 correct sorts reach 15/15 and completion, with a 93.3% checkpoint after 14;
- reset returns to 0/15 with no collected items; Play Again/replay reaches 100 again.

`SpawnLayoutMeetsHardRules` additionally fails the suite if any pair is <0.80 m, any item is
<1.00 m from a drop center, or any item is in the main walkway. The current layout has a
minimum pair distance of 1.00 m and minimum bin clearance of 2.16 m.

## Controls / setup

- XR direct interactors on both hands (trigger to grab/release). No throwing in this MVP.
- Smooth thumbstick move and snap-turn providers are attached to the XR Origin. The spawn yard is
  compact (items within ~3 m) so it is also reachable from the origin before locomotion is tuned.
- World-space canvas only for the progress board and completion/start signs; no screen-space
  gameplay overlay.
- Procedural audio/haptics are generated at runtime; no external art/audio assets are required.

## QA status (AC-01–AC-15)

Automated evidence is in `Logs/final-editmode2.xml`, `Logs/final-playmode2.xml`,
`Logs/sunnybackyard-build.log`, and the build/APK above. Device evidence is in QA's package:
`C:\Users\Nj\AppData\Local\hermes\profiles\qa-tester\cache\scratch\sunny-qa-evidence\QA_REPORT.md`
(emulator log, launch PNG, fresh PlayMode XML, 60 s Perfetto trace, and a 58.57 s recording).

The PICO Emulator (`Walkitecture_Test`, emulator-5554) is running; the APK installs, launches,
and holds ~60 FPS with no app crash/ANR. QA's report is on `c9c4989` (`8fd1307a...`); final
`98159eb` adds log-message-only fixes and is `444d340e621570e589f662984b63e78364fd64b33a97215a48b2c16ea00e4a69`
(54,332,121 bytes). Re-run PlayMode on the final hash; the device trace/recording are logically
representative but hash-stale. The recording and Perfetto trace are **idle**, not a scripted
15-sort/wrong-bin/outside-drop/reset playthrough; that device run is still pending.

| ID | Status | Note |
|---|---|---|
| AC-01 build/launch | PASS | Installed/launched on PICO Emulator 6.3.1; PID 8049; ~60 FPS; no fatal/crash/ANR. Non-critical warnings: `SpatialAdapter: Spatial Camera missing...` and emulator debug-messenger limitation. |
| AC-02 level contents | PASS (automated; device re-run pending) | 3 bins, 15 items, 5/5/5; hard PlayMode test enforces 0.80 m min pair, 1.00 m min bin clearance, and a clear walkway. Current layout: 1.00 m min pair, 2.16 m min bin clearance. |
| AC-03 grab/carry | PARTIAL | XR direct interactors/two hands and release logic pass; actual XR grab/two-hand carry needs device/hands. |
| AC-04 correct sorting | PASS | 15/15, 1/15 increments, 93.3% at 14, 100% and completion panel asserted. |
| AC-05 wrong-bin rejection | PASS | Four wrong-bin trials assert no progress, 1.8–2.2 m/s upward ejection with ≤0.35 sideways, >0.05 m rise, and not collected. |
| AC-06 edge cases | PASS (mostly) | Full 15-item run sorts every edge case correctly; not every edge case is individually tested in a wrong bin. |
| AC-07 progress math | PASS | 0→6.7→…→93.3→100, no change on wrong/outside, reset to 0/15. |
| AC-08 feedback timing | PARTIAL | Audio/haptic/popup/progress fire together and logs include timestamps; timing capture needs device. |
| AC-09 eject physics | PASS | QA asserts vy 1.8–2.2 m/s, sideways ≤0.35 m/s, rise >0.05 m, no progress, not collected. |
| AC-10 reset/replay | PASS | Reset to 0/15, 0 collected, 15 items; Play Again/replay reaches 100 again. |
| AC-11 comfort/accessibility | PARTIAL | Locomotion providers and world-space labels/icons asserted; seated/standing height and reach need device. |
| AC-12 stability/performance | PASS (idle trace; scripted device run pending) | 60 s trace: 3268 frames, avg 1.704 ms, p95 6.479 ms, p99 16.293 ms, max 48.016 ms, jank ≤4.85% per 2 s bucket. It was idle, not a scripted playthrough. |
| AC-13 audio | PARTIAL | Procedural clips and event logs exist; audible/non-clipping check needs device/listener. |
| AC-14 haptics | PARTIAL | Haptic payloads/logs emitted; emulator logs `no_device`, physical vibration not verifiable. |
| AC-15 evidence | PASS (evidence package; idle recording, scripted device run pending) | APK hash, emulator log, launch PNG, fresh PlayMode XML, 60 s trace, and 58.57 s recording are present; the recording is idle, not scripted. |

Overall: **build, automated logic, and the evidence package are green**; the remaining gaps are
device-only evidence (actual XR carry, audio/haptic perception, seated/reach, and a scripted
60 s device recording for full AC-12/AC-15). QA's report notes the idle-only trace/recording
caveat; a device re-run after this APK is the next step.