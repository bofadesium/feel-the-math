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
| **Codex** (OpenAI's coding agent) | Session 6: deep research with web search, a VR plan, and two lesson steps written in its own git worktree, each reviewed by Claude before merging |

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

## Session 2 — 2026-12-17: the full Calculus 1 course

**Developer prompt (summary):** follow a standard Calculus 1 course outline, broken into 8 units. You can't move on
to a unit until you master the one before it. End with a cumulative test of all eight units, set out like an exam,
where you type or speak every answer.

**What the agent did:**

1. Chose the rules and stated them up front:
   - A unit is mastered at 80% on its unit test.
   - Quizzes are practice and don't count.
   - A Test button lets you test out of a unit.
   - The exam has 24 questions (3 per unit), a 45-minute timer and a 70% pass mark, and opens after all 8 units are
     mastered.
   - All course text is written for this app rather than copied from the outline's source.
2. Built a pure C# learning layer (`FeelTheMath.Learning`), testable without Unity:
   - an expression parser that grades answers by meaning, sampling both expressions at many points;
   - a reader that turns spoken maths into expressions;
   - answer keys for numbers, expressions, antiderivatives up to a constant, lists and "does not exist";
   - mastery rules with saved progress.
3. Wrote the 8 units: 52 sections, each with an idea, a worked example, practice and a question pool, plus 6
   typed exam questions per unit.
4. Built the Unity side:
   - an answer pad with keypad, keyboard and speech-to-text (Android SpeechRecognizer, Windows dictation in the
     Editor), plus a build step that adds the microphone permission;
   - practice, quiz and exam steps;
   - two new hands-on steps: a limit at a hole, and a slope field;
   - the course map on the menu.
5. Tests: 87 pass with `dotnet test`. They include a check that every typed answer key accepts its own answer, and
   independent numeric verification of over 80 answers. Writing these caught four checker bugs and two wrong answers
   in the content (a washer volume and an unclear prompt); all six were fixed.
6. No Unity Editor was available in this session. The agent type-checked all runtime code with the .NET compiler
   against minimal stand-ins for the Unity APIs it uses, including the Android and Windows speech code paths. It
   compiles cleanly. A real Unity build and an emulator run are still to do.

## Session 3 — 2026-12-19: Pre-calculus, Unit 1

**Request (developer, summarized):** add pre-calculus as a visual way to close the gap of students not being ready for
calculus in college. Put it as a course before Calc 1, and make Unit 1 a really good, visual, intuitive VR demo.

1. The agent read the course code, then planned the course around Calc 1 readiness: each pre-calc unit builds what
   a Calc 1 unit needs. Unit 1, lines and rate of change, ends on the secant becoming a tangent.
2. It wrote Unit 1's content: 6 sections, quizzes, a unit test and a typed exam pool. Most answers have an
   independent numeric check.
3. It wrote three new hands-on steps (ramp, line sliders, secant squeeze) and a 5-minute demo lesson.
4. It moved the shared mastery-course logic out of the Calculus 1 class into `MasteryCourse`, and added course tabs
   to the menu.
5. It made the content tests run for both courses.
6. Checked on Linux without a Unity Editor. The agent installed the .NET 10 SDK in the developer's home folder
   (no system changes) and ran `dotnet test "Tools~/MathsTests"`: 95 of 95 passed, including the 8 content tests
   for each course. It type-checked all code against minimal Unity stand-ins, one assembly per asmdef (Maths,
   Learning, Runtime, EditMode tests), on .NET Standard 2.1 like Unity, in three build setups (Android, desktop,
   Windows editor with tests): 0 errors and 0 warnings in the project's code. A small harness then
   loaded the module catalog: both courses appear in order (Pre-calculus, then Calculus 1), every unit and exam
   builds its steps, and Calculus 1 keeps all 7 of its hands-on activities.
7. Then checked in the real Unity Editor (6000.3.30f1 on Linux, installed in the developer's home folder, project
   opened as a separate sandbox copy so the repo got no Library or settings changes). Two PICO packages
   (SpatialAdapter, MCP extensions) don't compile on a Linux editor without Android Build Support, so the sandbox
   copy left them out; the project's own code then compiled with 0 errors and the 95 EditMode tests passed inside
   Unity. A sandbox-only script played the "Lines in your hands" demo through Unity's real keyboard and mouse input
   and recorded it: all four hands-on steps were completed by their own logic. The recording showed the intro and
   wrap-up text overflowing the panel, so both were shortened.
8. Not yet checked: the Android/PICO build (APK), play on the headset, and the Windows editor with the PICO
   packages. A ChatGPT design critique was skipped because that account had hit its usage limit.


## Session 4 — 2026-12-19: a 3D graphing calculator (teammate branch, merged)

**Prompt (developer):** on another branch, make a graphing calculator in 3D VR for the PICO Emulator.

**What the agent did:**

1. Kept it an original tool built on the app's own parts: the expression parser, the answer pad (keypad, keyboard,
   speech-to-text), the board and runtime-generated meshes. It is one more `[LessonModule]`, so the menu picks it up.
2. Wrote a pure C# graph reader (`Learning/Graphing/GraphEntry`): it decides whether a line is a surface, a curve on
   the floor, a space curve or a point, turns extra letters into sliders, samples surfaces and curves inside the view
   cube (cutting them where they leave it or have no real value), and gives a plain message for lines it can't draw.
3. Built the Unity side: `GraphSpace` (the cube, axes, floor grid, double-sided surface meshes with a wire grid,
   labels that face you) and `GrapherStep` (four graph rows, keypad, sliders, zoom, turn, tilt, spin, examples,
   grab-to-turn, and pointing at a surface to read its height and slopes).
4. Tests: 38 new ones for the graph reader, 125 in all with `dotnet test`. No Unity Editor in this session: all runtime
   code was compiled against Unity's engine reference assemblies with the .NET compiler and builds cleanly. A Unity
   build and an emulator run are still to do.


## Session 5 — 2026-12-19: a trained student model (teammate branch, merged)

**Developer prompt (summary):** plan the next phase, then "max out my Claude usage by training a model that makes
math easier to study in a 3D world in the PICO Simulator". The agent proposed a four-step plan (gamification, fresh
problems from free sources, a trained model, an AI tutor); the developer made the model the priority.

**What the agent did (in a cloud session, no Unity Editor or emulator):**

1. Gave every question a stable id and skill key, and wrote `Tools~/CourseExport` to dump the course as JSON.
2. Looked for real learner data. The open knowledge-tracing datasets it tried (on Hugging Face) were blocked by the
   session's network, and none matches this course's sections anyway, so it wrote a learner simulator
   (`Tools~/StudentModel/simulate.py`) grounded in item response theory, prerequisite-gated learning, forgetting,
   and the app's real flow (mastery gates, test-outs, retakes, the exam).
3. Trained deep knowledge tracing (GRU) in JAX, compared it with baselines, and checked its estimates against the
   simulator's hidden truth. Four rounds, each driven by a failing check:
   - The C# tests found that five wrong answers *raised* an estimate. Added the DKT+ regularisers (Yeung and Yeung,
     2018) and made the simulator's wrong-answer feedback teach less.
   - The model rated a section answered wrong nine times as the learner's best. Cause: simulated learners had no
     uneven gaps, so per-section evidence wasn't worth learning. Added per-section knacks and misconceptions to the
     simulator, and per-section right / wrong counts to the model.
   - A 128-unit model didn't beat the 64-unit one, so the small, fast one ships.
4. Evaluated ways of picking practice questions on simulated learners (`evaluate_policy.py`). Finding, stated
   plainly in the report: in simulation, *which* section you practise matters much less than practising at all; the
   model's picks beat random by under a point. The model's strong result is its pass-chance prediction (correlation
   0.84 with the hidden truth), which became the course map's "pass chance".
5. Wrote the C# runtime: the model (`StudentModel.cs`, a GRU forward pass matching the Python reference to 1e-4), the
   saved answer history, smart practice, the skill report, and hooks in every graded step.
6. Tests: 97 pass with `dotnet test`. All Unity scripts type-check against Unity's reference assemblies
   (UnityEngine.Modules from NuGet). A Unity build and an emulator run are still to do.

## Session 6 — 2026-12-19: one app, research-led teaching, and riding the slope

**Request (developer, summarized):** merge the teammate's two branches with the Pre-calculus work, improve it a lot
using new ways to teach backed by deep research, understand VR design for what we're building, plan it with Codex
and delegate work to Codex, make the slope lesson immersive (the player rides down the slope with the ball instead
of the ball popping off the ramp), and come back with a finished app and a full demo.

**How the agents split the work**

| Agent | Did |
| --- | --- |
| Claude Code (Claude Opus, on the developer's Arch Linux laptop) | Merges and conflict fixes, the student-model integration fix, the ride, the comfort tunnel, wiring, reviews, Unity compiles, tests, the demo recording |
| Codex, read-only with web search | [Teaching methods research](docs/research/teaching-methods.md), [VR design guide](docs/research/vr-design-guide.md), [VR plan](docs/research/vr-plan.md) |
| Codex, writing in its own worktree | The grapher's lesson presets and the *Walk the graph* step; Claude read the diff, checked it touched no other file, then compiled and ran it in Unity |

**What happened**

1. Merged the three 0.4.0 branches on a local integration branch, so the original folders stayed untouched. The
   docs conflicts were additive. The real conflict was the Calculus 1 course file, which Pre-calc had moved onto a
   shared `MasteryCourse` base; the student model's smart practice and pass chance were moved onto that base.
2. **Caught a bug only the merge could show:** the student model's skill keys hard-coded `calc1`, so Pre-calc
   Unit 1 answers would have been recorded as Calculus 1 Unit 1 skills. Keys now carry the course id; the model
   only records skills it was trained on; a new test checks every question's key belongs to its own course. Codex's
   plan, written independently, flagged the same bug.
3. **Conflict between agents, settled by the developer's choice:** Codex's plan proposed a constant 0.5 m/s cart
   for comfort; the developer had chosen "sled with comfort tunnel, speed builds with the slope". Claude kept the
   developer's design and applied the VR guide's limits: level car floor, no camera tilt, a gentle 1 s start and
   stop, steady speed in between (top 2 m/s), an 80 degree tunnel, fades for jumps, B to stop, and a Watch mode.
4. Ride numbers live in pure C# (`SlopeRide`) with tests: the track's drop over run equals the slope, steeper is
   faster, flat never moves, and no frame jumps further than top speed allows.
5. **Verified in Unity 6000.3.30f1** (Linux editor, sandbox copy): 0 compile errors, 153 of 153 EditMode tests.
   A scripted demo drove the intro through Unity's real Input System; every step finished through its own logic.
6. Reviewing recorded frames found the ride's dashboard covering the track and the ball; it moved low and to the
   right, like a car dashboard. The first full recording also failed *Walk the graph*: the scripted player
   started 2.86 m from the board, past the step's 2.10 m start mark, so every segment was about 0.8 m off even
   though the slopes matched. The script now walks to the mark first; the final recording matched all three
   segments (mean error 0.02 to 0.03 m), and every step of the intro finished.
   A review of that recording (by the advisor model) then caught that, riding, the ball and the track were never
   on screen: on the steep slope the car's floor stuck out far enough to hide them, so a real rider would not have
   seen them either. The floor now ends just past your toes and the ball rolls 2.4 m ahead; the final recording
   logs the ball on screen in every ride. The same review caught the hill-in-3D text running past its panel.
7. **Not checked:** the APK build, a PICO headset (so ride comfort is untested on real people), and the Windows
   editor with the PICO packages.


## Session 7 — 2026-12-19: Graph world

**Request (developer, summarized):** after watching the 0.5.0 demo: make it more immersive and intuitive, with
more wow; the 3D graph was the best part, so make it bigger. Of three options Claude offered, the developer
picked **Graph world**: grow the 3D graph from desk size to room size and stand on it, with less text and more
show-don't-tell.

**How the agents split the work**

| Agent | Did |
| --- | --- |
| Claude Code (Opus) | Design, the walking and rolling maths (`SurfaceMotion`) with tests, Graph world, the calculator changes, the scripted demo and frame review |
| Advisor model | Critique of the design before building, and review of the recorded frames |
| Codex (ChatGPT) | Asked for a design critique, but it had hit its usage limit, so the advisor's critique was used instead |

**What happened**

1. The motion is pure C# with tests, before any Unity code: walking speed is measured along the ground (so a
   steep climb covers less floor), edges, gaps and walls stop you, and a ball accelerates downhill by the
   surface's gradient with friction, settles in a bowl, stays put on flat ground and stops at the edge.
2. **Bug found while building:** the hill lesson's ridge curve, tangent line and point P were all drawn at
   height 0, on the floor under the hill, in the earlier 3D step. They now lie on the surface; a new test checks
   that every lesson graph passes through P.
3. Comfort choices from the VR research of session 6: you never fall or jump, the height under your feet is
   smoothed, the view's edges darken while you walk, and entering and leaving fade. There is a **Step inside**
   button, not a pinch-to-grow gesture: a button works the same with a controller, a mouse or gaze.
4. **Found by reviewing the recorded frames, not by the logs:** the first recording passed every logged check,
   but the frames showed the coordinate and axis labels scaled up with the world, half a metre tall in your face,
   and the scripted ball drops aimed at the sky, so no ball fell. Labels now stop growing at 4x and the script
   aims at real points on the hill. The second recording showed the height and slope readout sitting in the middle
   of the view whenever you look down at the hill. It moved low and to the left, then (when the fourth recording
   showed it cut off at the edge of the view) back in and narrower. In the final video it still overlaps the hill
   when you look down; where it should sit needs a headset check.
   In the third recording the second scripted ball, aimed just past the summit, did not drop; the cause was not
   diagnosed. The script now aims at the slope facing you, and both balls drop.
5. **Verified in Unity 6000.3.30f1** (Linux editor, sandbox copy): 0 compile errors, 162 of 162 EditMode tests.
   The final scripted demo walked the whole intro, stepped inside the hill, walked up toward P with the feet
   staying on the surface (gap 0.000 m), dropped two balls that each rolled from height 3.8 down to the hill's
   foot, and came back with the player exactly where they had stood (0.000 m) and normal walking restored.
6. **Read, not run:** leaving Graph world by pressing Next or leaving the step (not B) restores the rig the same way.
7. **Not checked:** a PICO headset (so how walking on a moving hill feels is untested on real people), why a
   trigger pull just past the summit can drop nothing, Step inside on your own free-play surfaces (only the hill
   preset was run), the APK build, and the Windows editor with the PICO packages.
