# Changelog

Newest first.

## 0.2.1 — 2026-12-18: walking stays in the room

Found while playing the whole lesson in the PICO Emulator:

- **Walking (left stick or WASD) no longer goes through the board or off into the distance.** You can walk
  from 3 m behind the start up to 1.3 m in front of the board, and 2.5 m to either side, so the board
  always stays readable.
- **The instruction panel sits more in view** at the start (it was half off the left edge of the view).
- **The spinning solid follows you.** If you walked during an earlier step, it now appears in front of where
  you stand, never inside the board.
- **Q / E spin the solid** without holding the trigger, as the step's instructions say.
## 0.2.0 — 2026-12-17: check-yourself questions

- After each of the four activities there is now a short question with instant feedback:
  - **Speed:** a position graph that gets steeper. Is the walker speeding up, slowing down or steady?
  - **Flat tangent:** point at a spot on the curve where the slope is zero. The tangent is drawn where you point.
  - **Blocks:** do 4 left-edge blocks under a rising curve over- or underestimate the area?
  - **Volume:** if every radius of the spun solid doubled, how much bigger would the volume be?
- A wrong answer says why and greys out so you can try again. The right one turns green and explains the idea.
- Other modules can reuse the two question types: multiple choice with an optional picture, or point at a curve.
  Answers also work with the 1 / 2 / 3 keys.
- New maths helper `Calculus.FindRoots` grades "where is the slope zero" from the curve itself. Three new unit
  tests cover it (13 in total).
- Tested in the PICO Emulator: every question was answered wrong and then right with injected controller taps and
  keys.

## 0.1.0 — 2026-12-17: first build, tested in the PICO Emulator

- Builds to an installable APK (`com.bofadesium.feelthemath`) and runs in PICO Emulator 6.3.1; every step was
  played through with the PICO CLI's controller input injection. Screenshots in `docs/screenshots/`.
- The room now turns to face you a moment after start-up, so the board is straight ahead wherever the headset (or
  emulator) begins.
- Thinner pointer ray that starts a little in front of the controller.
- The solid in the spin step is smaller and lower, so it sits in front of the board instead of covering it.
- Short keyboard taps (Space, Backspace, T) always register.
- Fixed two compile errors found by the first Unity build.

## 0.1.0 — 2026-12-17: first lesson (Unity, PICO)

- Unity project created from PICO's official XR template with the PICO CLI (Unity 6.3, PICO XR SDK, URP).
- **Calculus in your body**, a 5-minute lesson in four interactive steps: speed as the slope of your live position
  graph, a tangent line you drag along a curve, blocks that split into an integral, and a curve you roll into a solid
  of revolution.
- Lesson framework: modules (`ILessonModule`) are found automatically and listed in the menu, with the roadmap
  (Calc 2/3, circuits and ODEs, linear algebra and ML, physics) shown as "coming next".
- Works with a PICO controller, a mouse, or gaze plus keyboard, so it can be finished in the PICO Emulator.
- Math library with 10 tests (`dotnet test "Tools~/MathsTests"`), README, testing guide, MIT license and AI log.
