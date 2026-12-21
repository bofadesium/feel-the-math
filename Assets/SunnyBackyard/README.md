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
- Size: `54,330,461` bytes
- SHA-256: `426c85753ddbcc35bea4256434b6cea64f8977adb5e38c788cb9c607df32a078`
- Build log: `Logs/sunnybackyard-build.log`
- Result: `Build Succeeded ... 0 errors`

## Tests

```bash
# 91 EditMode tests (87 Feel the Math + 4 Sunny Backyard rules)
unity test "C:/repos/feel-the-math" --mode EditMode --output Logs/final-editmode.xml --report-format nunit

# 4 PlayMode tests: bin/spawn balance, hard spawn-layout rules (0.80 m min pair,
# 1.00 m min bin clearance, walkway clear), the QA-only forward button, and the built-in
# QA scenario (wrong bins, eject velocity/rise, 15/15, 93.3% checkpoint, reset, replay)
unity test "C:/repos/feel-the-math" --mode PlayMode --output Logs/final-playmode.xml --report-format nunit
```

Latest results: EditMode `91/91 passed`; PlayMode `4/4 passed`.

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

`QaCenterButtonIsForwardFacingAndUnobstructed` verifies the QA-only center button
`Button_QA_Auto_Center` after `RecenterToHead`: it sits `head.position + flatForward * 1.8 m`,
at `head.position.y`, faces `-flatForward`, has an `XRSimpleInteractable`, and a ray from the
head along the flat forward hits the button and not another collider. The button is resized
to 0.8 × 0.6 × 0.14 m so it clears the floor at low device head heights.

## Controls / setup

- XR direct interactors on both hands (trigger to grab/release). No throwing in this MVP.
- Smooth thumbstick move and snap-turn providers are attached to the XR Origin. The spawn yard is
  compact (items within ~3 m) so it is also reachable from the origin before locomotion is tuned.
- World-space canvas only for the progress board and completion/start signs; no screen-space
  gameplay overlay.
- Procedural audio/haptics are generated at runtime; no external art/audio assets are required.

## QA status (AC-01–AC-15)

Automated evidence is in `Logs/final-editmode2.xml`, `Logs/final-playmode3.xml`,
`Logs/sunnybackyard-build.log`, and the build/APK above. Device evidence is in QA's package:
`C:\Users\Nj\AppData\Local\hermes\profiles\qa-tester\cache\scratch\sunny-qa-evidence\QA_REPORT.md`
(final PlayMode XML, 60 s Perfetto trace, and `final-build-recording-60s.mp4`).

The PICO Emulator (`Walkitecture_Test`, emulator-5554) is running; the prior `98159eb` APK
(`444d340e...`, 54,332,121 bytes) installed/launched (PID 25292) and held ~60 FPS with no
crash/ANR. The QA-button build `4a80eb35...` (`54,332,017` bytes) added the forward-facing
button; the current head-height build `426c8575...` (`54,330,461` bytes) adjusts
`Button_QA_Auto_Center` to `head.position.y` during `RecenterToHead` so it is not ~1 m above
a low device head. PlayMode is 4/4 on this build. The prior 60 s trace (3,580 frames / avg
0.866 ms / p99 5.166 ms / max 10.647 ms / 0 jank) and 59.47 s recording are from `98159eb`;
QA should reinstall `426c8575...` for the scripted device pass.
The trace/recording are **idle**, not a scripted 15-sort/wrong-bin/outside-drop/reset
playthrough, so AC-12 is PASS only with the idle caveat and AC-15 is conditional until the
scripted pass runs on the new build.

| ID | Status | Note |
|---|---|---|
| AC-01 build/launch | PASS | Installed/launched 98159eb on PICO Emulator 6.3.1; PID 25292; ~60 FPS; no fatal/crash/ANR. Non-critical warnings: `SpatialAdapter: Spatial Camera missing...` and emulator debug-messenger limitation. |
| AC-02 level contents | PASS | 3 bins, 15 items, 5/5/5; hard PlayMode test enforces 0.80 m min pair, 1.00 m min bin clearance, and a clear walkway. Current layout: 1.00 m min pair, 2.16 m min bin clearance. |
| AC-03 grab/carry | PARTIAL | XR direct interactors/two hands and release logic pass; actual XR grab/two-hand carry needs device/hands. |
| AC-04 correct sorting | PASS | 15/15, 1/15 increments, 93.3% at 14, 100% and completion panel asserted. |
| AC-05 wrong-bin rejection | PASS | Four wrong-bin trials assert no progress, 1.8–2.2 m/s upward ejection with ≤0.35 sideways, >0.05 m rise, and not collected. |
| AC-06 edge cases | PASS (mostly) | Full 15-item run sorts every edge case correctly; not every edge case is individually tested in a wrong bin. |
| AC-07 progress math | PASS | 0→6.7→…→93.3→100, no change on wrong/outside, reset to 0/15. |
| AC-08 feedback timing | PARTIAL | Audio/haptic/popup/progress fire together and logs include timestamps; timing capture needs device. |
| AC-09 eject physics | PASS | QA asserts vy 1.8–2.2 m/s, sideways ≤0.35 m/s, rise >0.05 m, no progress, not collected. |
| AC-10 reset/replay | PASS | Reset to 0/15, 0 collected, 15 items; Play Again/replay reaches 100 again. |
| AC-11 comfort/accessibility | PARTIAL | Locomotion providers and world-space labels/icons asserted; seated/standing height and reach need device. |
| AC-12 stability/performance | PASS (idle trace; scripted device UI pass blocked) | Final 60 s trace: 3,580 frames, avg 0.866 ms, p99 5.166 ms, max 10.647 ms, 0 jank frames across 30 two-second buckets. It was idle, not a scripted playthrough. |
| AC-13 audio | PARTIAL | Procedural clips and event logs exist; audible/non-clipping check needs device/listener. |
| AC-14 haptics | PARTIAL | Haptic payloads/logs emitted; emulator logs `no_device`, physical vibration not verifiable. |
| AC-15 evidence | Conditional until scripted device pass | APK hash, emulator log, launch PNG, 4/4 PlayMode XML, final 60 s trace, and 59.47 s idle recording are present; the recording is idle, not scripted. |

Overall: final build, automated logic, and the evidence package are green; AC-12 is accepted
only with the idle caveat and AC-15 remains conditional. The remaining gaps are device-only
evidence (actual XR carry, audio/haptic perception, seated/reach) and the scripted device UI
pass, which is blocked by the emulator's forward-only ray / off-axis start sign.