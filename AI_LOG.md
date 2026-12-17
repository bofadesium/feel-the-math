# AI development log

How Feel the Math is built with an AI coding agent. Kept for the **Best Use of Agentic Workflow** category; full
chat history is available on request.

## Tools

| Tool | Used for |
| --- | --- |
| **Claude Code** (Anthropic's coding agent, Claude model family) running on the developer's Windows PC | Planning, all C# code, docs, running the PICO CLI, Unity CLI, builds, tests and emulator checks |
| **PICO CLI** 1.0 (public release) | `project detect`, `project configure --platform unity`, `project create --template picoxr`, emulator control |
| **PICO agentic tools plugin** (installed by `pico-cli setup`) | Skills for Unity init, APK build, emulator use; `pico-dev-knowledge` knowledge-base queries |
| **Unity CLI** 1.3 | Editor install, licensing, open, batch build |
| **dotnet** 10 | Running the lesson math tests outside Unity |

Only public PICO tools are used.

## Session 1 — 2026-12-17: from idea to first lesson

**Prompt (developer):** build "Feel the Math" in the Unity track: short VR lessons where you learn calculus with
your body before formulas. Position graph that draws itself as you move, with speed as its slope; drag a line along a
curve for the derivative; stack blocks under a curve into an integral; spin a curve with your hand into a 3D shape.
First version: one 5-minute lesson, designed so later modules (ODEs and circuits, linear algebra and machine
learning, Calc 1–3 and Physics 1–2 tied to game mechanics) plug in. Test it with the PICO CLI on my computer.

**What the agent did:**

1. Checked the environment: PICO CLI installed and set up (region US), Unity CLI present, no Unity Editor yet.
2. `pico-cli project detect` → no platform; chose Unity from the request. `pico-cli project configure --platform unity`
   installed the PICO Unity skills into the repo.
3. Queried the PICO knowledge base for emulator limits: the PICO Emulator runs Unity XR apps but not hand tracking,
   haptics or passthrough, so the lesson uses controller ray + trigger with mouse and gaze fallbacks.
4. `pico-cli project create --sdk-type unity --template picoxr` created the project from PICO's official template
   (Unity 6.3, PICO XR SDK, URP, XR Interaction Toolkit).
5. Designed the architecture: a pure C# math library (testable without Unity), a lesson runner with
   `ILessonModule` / `LessonStep` and reflection-based discovery, and runtime-generated scenes.
6. Wrote the four interactive steps (motion graph, tangent, Riemann blocks, solid of revolution) and the menu with
   the roadmap.
7. Wrote 10 NUnit tests for the math and ran them with `dotnet test` (10/10 pass).
8. Wrote the README, testing instructions, license and this log.

**Decisions the agent made and why:**

- *PICO XR template, not Spatial*: the lesson is a fully immersive room you walk in, and the XR template runs in
  the emulator.
- *Everything built from code at runtime*: lessons stay plain C#, easy for an agent (or a person) to add, review and
  diff; no hand-edited scene YAML.
- *Three input paths (controller, mouse, gaze + keyboard)*: judges test in the emulator, so every step must be
  finishable without a headset.

## Session 1, part 2 — 2026-12-17: Unity build and emulator test

**Developer:** installed Unity 6000.3.30f1 with Android, signed in, activated a Personal license and accepted the
Editor terms (the agent does not accept licenses or sign in on the developer's behalf).

**What the agent did:**

1. Batch-imported the project and ran `Feel the Math > Set Up Project` headless. The first compile found two errors
   (a namespace that shadowed the `Calculus` class, and `CommonUsages` existing in both XR and Input System); fixed.
2. Built the APK in batch mode (`FeelTheMathBuilder.BuildApk`, 54 MB) and installed it in the PICO Emulator 6.3.1
   that the PICO CLI had started.
3. Played the lesson end to end with **`pico-cli emulator input tap / drag`** (injected controller ray presses and
   drags) and `adb` key events, reading progress from Unity's logcat lines and checking each step with
   **`pico-cli capture screenshot`**.
4. Fixed what the screenshots showed: the emulator's head starts 1.25 m to the side, so the room now recenters on
   the head after start-up; the pointer ray started at the eye and looked like a big wedge; the spun solid was too
   large; quick key taps were missed (now edge-detected per frame). Rebuilt and re-verified.

Result: menu, all four interactive steps and the recap work in the emulator with injected controller input.
Screenshots are in `docs/screenshots/`.

## Session 1, part 3 — 2026-12-17: check-yourself questions

**Developer prompt (summary):** "Does it give you questions after showing you how to do it?" The agent proposed
four questions; the developer said yes.

**What the agent did:**

1. Added two reusable question steps to the lesson framework. `ChoiceQuizStep` shows answer buttons with an
   optional picture. `PointQuizStep` asks you to point at a curve.
2. Wrote one question for each activity, each with feedback for every wrong answer. The flat-tangent check
   finds the right spots with a new `Calculus.FindRoots` helper, so the answer can't drift from the curve. Added
   unit tests for the helper and for the facts two of the questions rely on (left blocks underestimate a rising
   curve; doubling the radius quadruples the volume).
3. Rebuilt the APK and answered every question wrong and then right in the PICO Emulator. It used `pico-cli
   emulator input tap` on the answer buttons and the curve, plus adb number keys, and checked each result in
   logcat and in screenshots.
