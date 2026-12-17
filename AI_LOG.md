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

<!-- Next sessions: Unity install and licensing, first APK build, emulator test with screenshots. -->
