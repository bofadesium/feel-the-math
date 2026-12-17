# Changelog

Newest first.

## 0.1.0 — 2026-12-17: first lesson (Unity, PICO)

- Unity project created from PICO's official XR template with the PICO CLI (Unity 6.3, PICO XR SDK, URP).
- **Calculus in your body**, a 5-minute lesson in four interactive steps: speed as the slope of your live position
  graph, a tangent line you drag along a curve, blocks that split into an integral, and a curve you roll into a solid
  of revolution.
- Lesson framework: modules (`ILessonModule`) are found automatically and listed in the menu, with the roadmap
  (Calc 2/3, circuits and ODEs, linear algebra and ML, physics) shown as "coming next".
- Works with a PICO controller, a mouse, or gaze plus keyboard, so it can be finished in the PICO Emulator.
- Math library with 10 tests (`dotnet test "Tools~/MathsTests"`), README, testing guide, MIT license and AI log.
