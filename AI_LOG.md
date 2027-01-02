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
| **Codex** (OpenAI's coding agent) | On the Pre-calculus branch: deep research with web search, a VR plan, and two lesson parts written in its own git worktree, each reviewed by Claude before merging |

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
   compiles cleanly. A real Unity build and an emulator run were still to do then; both were done on 21 and
   22 December (see parts 2 and 3 at the end).

## Session 3 — 2026-12-19: a trained student model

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
   (UnityEngine.Modules from NuGet). A Unity build and an emulator run were still to do then; both were done on 21
   and 22 December (see parts 2 and 3 at the end).

## Session 3, part 2 — 2026-12-20: a fuller training pass

**Developer prompt:** "start training" (and earlier: max out the usage on training the model).

**What the agent did:**

1. Simulated 4 times more learners (48,000, about 7.2 million answers) in parallel, keeping the same 600 held-out
   learners so every model is compared on the same people (`compare.py`, [comparison.md](Tools~/StudentModel/comparison.md)).
2. Tried one change at a time and kept what helped:
   - 4 times the data: about the same. 128 hidden units instead of 64: about the same. So neither data nor size was
     the limit.
   - Training against the simulator's true chance of each answer instead of the 0/1 outcome: mastery error 0.130 to
     0.108. The noise in right / wrong answers was the limit.
   - Telling the model the kind of question each answer was: no gain, so the model doesn't use it (the app still
     records it, to match the training log).
   - Also training every mastery estimate against the learners' hidden knowledge: the best, with mastery error 0.106
     and the pass-chance correlation up from 0.73 to 0.83.
   - The best recipe at 128 units: a little better on every measure, but 2.6 times the size and work per answer
     on the headset, so the 64-unit model ships.
3. Shipped the best model, re-ran the 97 tests (the C# model still matches the Python one to 1e-4) and the
   practice-policy comparison, and updated the reports.

## Session 4 — 2026-12-19: a 3D graphing calculator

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
   build and an emulator run were still to do then; both were done on 21 and 22 December (see parts 2 and 3 at the end).

## Pre-calculus branch — 2026-12-19: Unit 1

A teammate and their own agents wrote this session and the next two on a branch. It was joined with `main` on 26 December
(see the last session).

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

## Pre-calculus branch, part 2 — 2026-12-19: one app, research-led teaching, and riding the slope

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

## Pre-calculus branch, part 3 — 2026-12-19: Graph world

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
3. Comfort choices from the VR research of part 2: you never fall or jump, the height under your feet is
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

## Session 5 — 2026-12-20: the Calculus 2 course

**Developer prompt (summary):** create a Calculus 2 branch and a Calculus 2 folder, build a lesson plan for Calculus 2
from a pasted course outline (6 units), and do the same as for Calculus 1.

**What the agent did:**

1. Mapped the outline's 6 units and their topics onto 42 sections, and wrote the plan
   (`Assets/FeelTheMath/Scripts/Learning/Calculus 2/LESSON_PLAN.md`). It left out the outline's proof videos and
   calculator-only practice, and says why in the plan. All text is written for this app.
2. Wrote the content in the same format as Calculus 1: each section has an idea, a worked example, practice with a
   hint and a question pool; each unit has quizzes and 6 typed exam questions. 243 questions in all.
3. Moved the unit, quiz and exam flow out of the Calculus 1 course class into a shared `MasteryCourse`, so both
   courses use the same code. Added a course switcher to the menu.
4. Built three new hands-on steps: throwing a ball along a parametric path, partial sums of a geometric and the
   harmonic series, and Taylor polynomials of sin x.
5. Tests: the content tests now run for both courses (95 pass). For Calculus 2 they verify 93 answers by an
   independent computation, including RK4 solutions of the differential equations.
6. No Unity Editor was available. The agent type-checked all runtime code with the .NET compiler against
   stand-ins for the Unity APIs; it compiles cleanly. A Unity build and an emulator run were still to do then; both
   were done on 21 and 22 December (see parts 2 and 3 at the end).

## Session — 2026-12-22: design fixes

**Developer prompt (summary):** review the visual design of the new interface, then start the first five fixes on a
new branch: center the graph, fix the menu overflow, sharpen the text, stop text showing through solid objects, and
stop the pointer covering the graph.

**What the agent did:**

1. Found the problems by projecting the layout numbers in the code to what the emulator's camera sees, and by looking
   at the earlier emulator screenshots. The same projection was used to place the new calculator layout.
2. Made the changes listed in the changelog. `GraphSpace` takes its size as a parameter, using the version already
   written on the `integration/feel-the-math` branch.
3. Used a small text shader rather than TextMeshPro, which needs its resources imported in the Unity Editor.
4. All 143 .NET tests pass, and the runtime code compiles against Unity's engine reference assemblies without the
   Input System parts. No Unity Editor was available: the shader, a Unity build, the look in the emulator and the
   frame rate were still to be checked then; see parts 2 and 3 below.

## Session, part 2 — 2026-12-22: the design fixes in the emulator

**Developer prompt:** "run the Emulator test on my Windows PC".

**What the agent did:**

1. Built the `design-fixes` branch with Unity, ran it in the PICO Emulator 6.3.1 and played it with the PC's own mouse
   and keys, as a judge would, not with injected input. The app ran without a crash. The test found four problems: PC
   keys do something else in the emulator than the guides said, `y = sin x` drew nothing, `z = x^2 - y^2` had a
   saw-tooth edge, and some titles and text ran off their panels.
2. Reported them and offered to fix them. The developer was away, so the agent went ahead on a separate branch without
   waiting for an answer: nothing on `main` or `design-fixes` changed, and the developer can drop the branch.
3. Found the cause of the missing curves by measuring in the Unity Editor which way each line faces: Unity's line
   renderer needs two points more than 3.16 mm apart before it can tell where a line is going.
4. Made the changes listed in the changelog. To see that text fits, it measured every text on 1,646 screens of the app
   (each step, question and answer): 201 ran over an edge or into other text before, none after.
5. Had three reviewer agents try to break the changes. They found that steep surfaces such as `z = ln x` ended in one
   long flat piece, that tall domes had gaps, and that the keypad could not type arctan. All three are fixed. A usage
   limit stopped the reviewers before they finished.
6. Tests: 177 with `dotnet test` and 21 more in the Unity Editor. The agent put the old faults back to check that the
   new tests catch them, and they do.
7. Ran the final build in the PICO Emulator again and entered graphs on the in-app keypad with injected taps:
   `y = sin x`, `x^2 - y^2`, `ln x`, `1/x`, a tall dome, a helix and `a sin x`. All draw correctly. With `ln x` on
   screen the app averaged 57 of 60 frames a second, and the pointer dot sits on its steep part. The PC's Delete key
   went to the next step. Space for Back, dragging, the long titles and the `arc` key in a question were left for
   part 3.

## Session, part 3 — 2026-12-22: the APK in the emulator

**Developer prompt:** "Build the APK in Unity (Feel the Math > Build APK) and try it in the PICO Emulator. Your AI log
says the calculator, Calculus 2, the student model and the latest design fixes hadn't been run there when those entries
were written."

**What the agent did:**

1. Built `FeelTheMath.apk` from commit 3c1692c with the method behind **Feel the Math > Build APK**, run from the
   command line. It also built a throwaway copy with **Unlock All Units** ticked, because a new player can only open
   Unit 1 of each course.
2. Release APK, in the PICO Emulator 6.3.1: the menu; the calculator (the Saddle example, and `y = sin x` from the
   keypad); smart practice, where the student model's estimate rose from 43% to 45% after a right answer and fell from
   52% to 42% after a wrong one; and Calculus 2 Unit 1 up to its second practice question, with a typed answer marked
   right.
3. Unlocked copy: the longest title (Calculus 2 Unit 5) fits the board; in the Unit 2 test, `(1/5)arctan(x/5)` typed
   with the new `arc` key was marked right; Unit 6 opened and ran to its first practice question.
4. Controls in the emulator's own window: Delete is Next and Space is Back, but Space did nothing until the view had
   been clicked once. Dragging with the left button moved the point along the curve; the right button turns the head.
   The guides now say so.
5. Frame rate: 60 of 60 on a Calculus 2 practice step, 54 on average (39 at the lowest) with `y = sin x` in the
   calculator. No crash was logged.
6. Not run: the rest of the Calculus 2 lessons and the final exams in this build, speech input (the emulator has no
   speech service), and a real headset.

## Session — 2026-12-23: ceiling lights

**Developer prompt:** "One of the feedbacks from a user were: 'I feel like currently environment feel a bit stale and
there could be feature like lighting from ceiling for instance.' Fix that, and send screenshots of the update"

**What the agent did:**

1. Captured the release APK in the PICO Emulator 6.3.1 as the "before": a board on a floor in an empty dark space.
2. Added `RoomLights` and two small shaders: a room with nine hanging lamps. Each lamp's light on the room is an exact
   line integral, added up once per vertex at start. Tuned the look with renders from the Unity Editor.
3. The first version made the thin lines of the 3D graph's cube hard to see, so the wall behind it was made darker.
4. Tests: 199 of 199 pass in the Unity Editor.
5. Built an APK and captured the same views in the emulator: the menu, the 3D calculator and the first lesson.
6. Frame rate on the menu, old and new build in turn, twice each, 24 seconds a time: 59.7 and 56.4 frames a second for
   the old one, 52.8 and 55.8 for the new one, of 60. The readings vary a lot from run to run. In the calculator with a
   surface: 57.2 before (10 seconds), 56.6 after (18 seconds). A real headset was not tested.

## Session — 2026-12-23: lecture hall

**Developer prompt:** "Make the environment more math related, like the screen should be a chalkboard, and the pointer
should be a chalk. Have sliding chalkboards for previous page the user was on. Make it a university lecture hall with
rows of elevated floors with desks. Have a window outside and the outside is a green grids."

**What the agent did:**

1. Replaced the plain room with a lecture hall built in code: five raised rows of desks and seats, windows on three
   sides, and a landscape of green grid lines outside. The ceiling lamps stayed and got longer.
2. Turned the screen, the side panel and the calculator's console into chalkboards, and the pointer into a stick of
   chalk. The last two pages slide to boards on the right; they are pictures, blank while a score is kept.
3. Found while testing: starting the app facing another way left boards and buttons dark, because the scene's light
   didn't turn with the room. Fixed.
4. Had a second agent review the behaviour. It was right that the page kept from the calculator had pieces of the graph
   over its words, that the graph showed through the old page as it slid away, and that the chalk sank into slanted
   boards; all three were seen in the emulator and fixed. Smaller fixes: boards also go blank in smart practice, and a
   trigger pull on a kept page no longer acts on the lesson. A second review, of the drawing code, stopped at a usage
   limit before it reported; the agent read that code again itself instead.
5. Tests: 212 of 212 pass in the Unity Editor, 13 of them new.
6. PICO Emulator 6.3.1: the menu, a lesson, the calculator, smart practice, a unit test's first question and the kept
   boards. Frame rate of 60 in the last build, 12 seconds each: menu 60, calculator with a surface 56.6 (43 at the
   lowest). The first hall build and the build before it, run in turn, showed no real difference.
7. Not tested: a real headset, and the trigger pull on a kept page in the emulator (only in a Unity test).

## Session — 2026-12-25: real-world math

**Developer prompt:** "Make applicational scenarios. Find a way to relate it to the real world and make an environment
where they can interactively play around with the numbers. For example, for calc 1, you can talk about displacement vs
velocity vs acceleration based on how they are moving in VR."

**What the agent did:**

1. Added a menu entry, **Real-world math**, with five situations: walk it, stop the car, fold a box, fill a tank and time
   the doses. Each is also a page in the matching course unit.
2. For the walk, velocity and acceleration come from the best parabola through the last 0.8 seconds of head positions, so
   the graphs run about 0.4 seconds behind.
3. Tried a first version in the PICO Emulator 6.3.1 and changed what was hard to read: arrows and a green gate in the
   room for the walk, a displacement graph that zooms to fit, a time axis counted back from now, the box's colours, and
   the tank's messages.
4. The walk page used more processor time than the others. Rounded corners on its dense curves were part of it; without
   them the app's use on that page fell from about 650 to 540 ms per second. The menu uses about 420.
5. Tests: 223 of 223 pass in the Unity Editor, 11 of them new; 183 of them also run without Unity.
6. Emulator: all five situations were finished. The walk was driven both by holding W and S and by moving the head. The walk
   page runs at 60 frames a second of 60 for most of the time, with drops to about 45 for a second or two. Not all of the
   cause was found; the PC was also busy with other programs.
7. Not tested: a real headset, and the pages inside the course units in the emulator (only in a Unity test).

## Session — 2026-12-25: teach the class

**Developer prompt:** "Implement Feyman's technique, use text-to-speech to make the user explain what their learned to a
class, and the knowledge-tracing model can determine if they understand the concept or not. You are free to train the
model until I say stop or tweak it however you please. To apply the Feynman Technique to calculus, don't try to tackle the
entire subject at once—break it down into single core concepts and explain them without using formulas." Two worked
examples followed, a derivative as a speedometer and an integral as adding up slices, each in four steps: pick a concept,
explain it, find the gap, go back to the source.

**What the agent did:**

1. Took "text-to-speech" to mean both directions: the learner's speech becomes text, and the students' questions are read
   out.
2. Added **Teach the class**: eight concepts, fifteen students who nod, raise a hand and ask about the gap, a lectern with
   a keyboard and ready sentences, and a moving picture per concept for the way back to the source.
3. Trained a small model that hears four key ideas and two mix-ups per concept. Its practice texts were written by a
   language model on the PC and read out by Windows' voices to Windows' own speech recognizer, so that it learns from real
   recognition mistakes. A first version accepted only 50 of the 96 right answers in a test that other agents had written
   without seeing the practice texts. So its words now start from the word table of Gemma 4 12B, it is told which question
   was asked, and it learned from six earlier models. That left one weak spot: of the right answers to a question about a
   mix-up, it accepted 4 of 16. "No, it can go past it" sounded like the mix-up "it can never go past it". So the practice
   now has pairs of sentences that only a "not" tells apart, a no with a reason counts, and two questions are clearer. On
   the half of the test that was kept for the report, the shipped model accepts 41 of 48 right answers (the first one 24)
   and refuses 42 of 48 wrong ones (45). As a computer voice speaks them it accepts 29 (21) and refuses 46 (45), but only 3
   of the 16 about a mix-up: the recognizer loses most of those short sentences.
4. Trained the knowledge-tracing model again on 96,000 simulated learners, 36,000 of whom also explain things. On 1,500
   others, its estimate right after an explanation is off by 0.131 on average, against 0.164 for the model before it, which
   knows nothing about explanations. For learners who never explain anything it is as good as before (0.105 against 0.106).
5. Four agents were to go through the labels of the practice texts once more. The AI tool's own safeguards stopped that
   job. Nothing from it is used, and it wasn't repeated: where the first two passes disagree, a label is left out.
6. Had other agents review the lesson, the speech code, both training pipelines and the documents, and others try to
   disprove what they found. In the last full round, 31 findings were left; all are dealt with. Of a final check by three
   agents, one finished, on what goes into the commit. The other two stopped at a usage limit; the agent read the changed
   code again itself instead.
7. Tests: 300 of 300 pass in the Unity Editor, 77 of them new; 240 of them also run without Unity.
8. PICO Emulator 6.3.1: two explanations from the menu to the results. In the last one, about limits, a wrong ready
   sentence brought up the question about it, "no, it can go past it", typed on the lectern, settled that, and the results
   said "Almost there", 51% before and 56% after. Also ending early, and the message that there is no speech recognizer.
   Frame rate of 60, 14 seconds each: 59 facing the class (52 at the lowest), 58 at the source (46).
9. Not tested: a real headset, speaking out loud to the app (the emulator has no speech recognizer), and real learners.

## Session — 2026-12-26: the app's own speech recognizer

**Developer prompt:** "yes", to the agent's question whether it should download the speech recognizer Vosk (a 13.5 MB library
and a 40 MB model, Apache 2.0) and try building it into the app, so that speaking also works in the emulator and on headsets
without a recognizer.

**What the agent did:**

1. Built Vosk 0.3.75 and its small model of American English into the app. It works on a thread of its own, so the picture
   doesn't stop while it loads (about 2 seconds) or listens. The device's own recognizer is only used if it can't start.
2. For explanations it writes down any words. For answers and graphs it gets a list of 233 words and phrases it may expect.
   It doesn't know "secant", "cosecant" and "cotangent", so the list spells them with words it knows, such as "c can't".
3. Wrote rules for what people say and what they leave out: words that sound alike ("arc ten" is arctan), lead-ins ("the
   slope is"), mixed numbers, and brackets, which hardly anyone says: "one over two x" is 1/(2x). Typed answers don't go
   through these rules.
4. Tuned both in the emulator with 1,380 recordings of the courses' 230 different answers, made with two of Windows' computer
   voices at different speeds and partly in other words: 1,353 (98%) are graded right. Then two more AI agents (Claude Sonnet)
   wrote down how students would say the same answers. Half of those wordings stayed unused until the end, and 214 of those
   230 recordings (93%) were right. What went wrong there more than once was fixed afterwards.
5. Had other agents (Claude Sonnet) look for mistakes. They found 14 in the code and the documents, then 14 kinds of phrases that
   were read wrongly and 4 problems on the answer pad. All are fixed, most of them with a test. 2.2 million random phrases then
   led to no crash.
6. Ran the half of the explanation test that was kept for the report through it, once: with 5.8% of the words wrong, the
   class accepts 40 of 48 right answers and refuses 41 of 48 wrong ones. With Windows' recognizer, which got 24.6% of the
   words wrong, it was 29 and 46. The model that listens to explanations was good enough as it was, and stays the same.
7. Four recordings of 13 minutes each, with pauses, noise and quiet speech: no crash, and 4,467 of 4,517 words right.
8. PICO Emulator 6.3.1, with recordings instead of a person: the question for the microphone, both ways; explaining and
   answering in the lesson; answers in a unit test, and in the final exam, in a test version with all units open and a limit
   of 4 minutes; the graphing calculator; pressing Submit, Next, Stop or a key in the middle of an answer; a silent
   microphone; leaving the lesson or the app while it listens. The frame rate stays at 60 of 60, apart from a dip to 53 or
   more in the second after Speak is pressed. The recognizer takes about 170 MB of memory, and some 30 MB more for every
   minute of an explanation.
9. Tests: 470 of 470 pass in the Unity Editor, 170 of them new; 410 of them also run without Unity.
10. Not tested: a real voice, a real headset, and Bluetooth microphones.

## Session — 2026-12-26: joining the Pre-calculus branch, and release 0.7.0

**Developer prompt:** "do both", to the agent's questions whether it should build a new release from `main`, and whether it should
merge the teammate's branch into `main`.

**What the agent did:**

1. Merged the branch into `main`. The two had grown apart since 19 December, and 14 files were in conflict. Where both sides had
   built the same thing, such as the shared `MasteryCourse` and the course switcher, it took one version and added what the
   other did better: a tab for each course, and names for a course's own exam.
2. Looked for what a merge doesn't show, and found:
   - The ride and the room-sized graph would have stood in the middle of the new lecture hall and its hills. The hall now makes
     way for them.
   - In the emulator, walking moves the head, not the player. Whoever had walked around inside a graph would have come back metres
     away from the board. The app now puts you back where you stood, whichever way you moved.
   - Two dead ends for anyone with only a mouse: *Squeeze the gap* needed a thumbstick, and the only way out of a graph was the B
     key. Holding the trigger now closes the gap, and the graph's panel has a **Back** button.
   - Git had put one property in twice and dropped the separators in the calculator's readout, both without a conflict.
3. Had other agents (Claude Sonnet) review the merged code twice, and others check what they found. All nine findings were right.
   Among them: the arrow that points uphill had lost its head, the ride down slope 2 looked like slope -2, a line only dragged
   past the stars counted as matched, and a retaken readiness check asked the same six questions again. The agent found one more
   itself: your own line in *Walk the graph* could be invisible. All are fixed, most of them with a test. Quizzes and exams of
   every course now ask other questions on a retake.
4. Had the README, the test guide and the changelog compared with the code, line by line. Ten statements were wrong, such as a
   button's name and what an exam's last button does. All are corrected.
5. Let Unity draw every step of the merged lessons and looked at the pictures, standing and sitting. They showed what no test had
   noticed: the car's dashboard was tilted away from the rider, a steep hill covered the panel with its **Back** button, and the
   orange tangent of *Squeeze the gap* lay hidden under the yellow secant. All are fixed, and tests now check that signs face the
   learner and that no hill covers them.
6. Tried the release build in the PICO Emulator 6.3.1, with only the mouse and a few keys. Every step can be finished, at 49 to
   60 frames a second, and the progress saved by version 0.4.0 is still there. The emulator's window shows 40 degrees to each
   side, and that cut off parts of the ramp, the car's dashboard and the panel inside a graph. All of it is in view now. On the
   ride, the labels of the rise and the run face you, and from the side you see the car from its start. The panel's **Back**
   button is wider, because the emulator aims a click from the other eye than the one you see with. The tests now check all this
   against the emulator's window.
7. Took the README's pictures again, in the emulator. The old ones showed the room from before the lecture hall.
8. Tests: 521 of 521 pass in the Unity Editor, and 442 of them also run without Unity.
9. Not tested: a real headset, so nobody knows yet how the ride feels.

## Session — 2026-12-27: story mode

**Developer prompt:** "Let us gamify the experience. Make a story mode with an easy, medium, and hard difficulty, and each difficulty
depends on the grade that you must reach to go to the next level. Easy is a 70, Medium is an 80, and Hard is 90. ..." The prompt goes
on to name the courses of each difficulty, 5, 4 and 3 passes for failed exams, credits that buy hints, 50 minutes of studying and 10 of
doodling, unlimited time to study, and three exams: multiple choice, short answers, and a verbal one.

**What the agent did:**

1. Filled the gaps in the rules, each with a default that is easy to change: every exam needs the grade on its own; passes belong to a
   topic and are shared by its three exams; without one left, the topic starts over; a right answer earns 10 credits and a hint costs
   30; the three difficulties are open from the start, and the topics inside a course open one by one.
2. Wrote 39 topics: units 2 to 6 of Pre-calculus, and Statistics, Calculus 3, Linear Algebra 1 and 2, Differential Equations and
   Applied Electromagnetism. A second calculation in the tests checks the answers.
3. Wrote a scene, a page of words and the verbal questions for all 54 topics, and a listener that finds key ideas by their words. It was
   tuned and tested with answers that the agent had written itself, which says little about real learners.
4. Built the screens: the map with a 3D observatory, a page per course and per topic, the lessons, the three exams and the doodle board.
5. Let Unity draw 50 of those screens and looked at them. That showed a grade that touched the word beside it, a definition given
   twice, and "Right!" followed by "Correct!".
6. Wrote tests that play the story through its buttons and open every question of every course on the board. They found results of long
   verbal exams that ran into the buttons below them. That is fixed.
7. Played it in the PICO Emulator with the pointer: a lesson, practice, a hint, a failed exam, a multiple-choice exam passed with 10 of
   10, a question of the verbal exam answered out loud by a computer voice, a drawing, the break after 50 minutes (the clock was moved
   forward), and an observatory with all nine parts repaired. It ran at 50 to 60 frames per second.
8. Made a vertical demo video from those recordings.
9. Not tested: a real headset, real voices, and learners. Nobody has played a whole course from start to end.

## Session — 2026-12-30: bug hunt

**Developer prompt:** "max out my usage". The agent that coordinates the project read this as asking for useful work, and gave this
session a thorough bug hunt.

**What the agent did:**

1. Read the code of the lessons, the answers, the speech, story mode and the 3D grapher, and looked for things that can go wrong.
2. Read all 1,970 questions with their answers and explanations, every section's text, and the words and model answers of the verbal exams.
   No wrong answer key turned up. One definition was not exact: the ratio of a geometric series.
3. Fixed the bugs listed in the changelog and added 28 tests. 22 of them fail on the old code; the others check that nothing else
   changed. A speech test that failed now and then because of how it waited is fixed, too.
4. Tests: 682 of 682 pass without Unity. There was no Unity on that machine, so the screen tests ran against a small stand-in for it:
   95 of 95 pass. 11 more need Unity's real meshes or pictures and were left out.
5. Not tested: the Unity Editor, a build of the app, the PICO Emulator, a headset, and real voices.

## Session — 2026-12-30: talking with the class

**Developer prompt:** "https://github.com/huggingface/speech-to-speech incorporate this into the Feymann's Technique, where you have to
explain a concept to the class."

**What the agent did:**

1. Read speech-to-speech's README, protocol and server code. It is too big for a headset, so it runs on the learner's PC and the app connects to it.
2. Wrote the connection, a listener that falls back to the app's own recognizer, the student's voice in the room, and the conversation in
   Teach the class. The app's own models still find the gaps and grade the answers.
3. Tried three language models as the student. The first instructions made the smallest one give the answer away when it should only say hello;
   examples in place of rules, and less randomness, fixed that.
4. The EditMode tests didn't compile since the last merges. They do again.
5. Tested with the real server in the PICO Emulator, with a computer voice as the learner and the PC's microphone off: hello, an
   explanation, a question about it, a vague answer that the student didn't accept, a good answer, thanks, and the result. The
   text arrives about 0.7 s after the voice stops, and the student starts to talk about a second after being asked. Without the
   server the same lesson ran as before.
6. The real server and model changed three things: the examples became turns of the conversation, `base` replaced `small.en` as the
   recognizer because it is three times as fast on the CPU, and a student now says thank you with the whole idea, in a sentence.
7. Not tested yet: a headset, a real voice, and any concept other than derivatives with the real server.

## Session — 2026-12-30: a version for Android phones

**Developer prompt:** "Can you make the Feel the Math work on my phone?", then "send an apk version as well".

**What the agent did:**

1. Read this as: the same app on an ordinary Android phone, with fingers and without a headset, as a second APK that leaves the PICO
   build alone.
2. Kept the lessons as they are. They read one pointer with a trigger, so the phone gives them one: a finger. A new view splits the
   screen into the lesson's text and the room, and frames the board and the 3D objects by itself. The 3D grapher got an upright console.
3. Put the phone's rules (what fingers mean, framing, other words for "trigger" and "B") into plain C# with 16 tests. One of them reads
   the text in the app's source and fails when a lesson asks a phone for a controller.
4. Added **Build Phone APK**. It starts no XR loader, builds a temporary copy of the scene without the XR rig, uses its own app id, and
   puts the project's settings back.
5. Merged the conversation with the class into it when that reached main. On a phone, the camera goes back to the bubble when a student speaks.
6. Tests: 698 of 698 pass without Unity. All scripts, the build scripts and the Unity tests were type-checked, some of it against
   stand-ins for Unity's own code.
7. Not tested yet: the Unity Editor, the phone build itself, an emulator, and a phone.

**Then, on 2026-12-31, on the developer's PC:**

1. Built the APK with Unity 6000.3.30f1 and ran it as a flat window in the PICO Emulator, because no phone emulator was installed there.
   Went through the menu, a practice question, the tangent, walking, the ride, the 3D grapher, a walk inside a graph, Teach the
   class and the first pages of Story mode, with taps, swipes and two-finger gestures sent from the PC.
2. Found and fixed: after the 3D grapher the left column stayed black, because its camera was destroyed together with the
   calculator it was showing; the first press of Android's Back did nothing; after a walk the next pages were seen from the side.
3. Made small print larger on the phone, gave the 3D grapher **Zoom to keys**, hid that button where there are no keys, and
   reworded the last sentences that asked a phone user to turn round. The build now puts the scene list and the render settings back.
4. Two review agents read the changes and found three small faults, which are fixed. Five new Unity tests cover the fixes.
5. Not tested yet: a real phone or a phone emulator, speaking on a phone, the exams, and the doodle board.

## Session — 2026-12-31: a tutor in story mode

**Developer prompt:** "Incorporate this skill as a story/career mode option", with a file that describes a Socratic tutor: placement,
a skill map from 0 to 5, one question at a time, spaced review and a final assessment.

**What the agent did:**

1. Read the file as a description of a game mode, and built it into every topic of story mode as **Learn with Quill**.
2. The skills are the lessons of a topic, and the questions are the ones the app already has, so it works offline and without a
   language model. What a tutor would make up on the spot became rules: a simpler question from the same lesson, the explanation with
   gaps, another answer held against the learner's.
3. Every wrong pick is doubted, so about half of the right ones are, too. Otherwise the doubt would give the answer away.
4. Chose, for each of the 295 skills, the word or question that the learner explains to the class for a 5.
5. Tests: 701 of 701 pass without Unity, and 826 of 826 in Unity, 23 of them new. One opens every page of the tutor with every question.
6. Played one topic in the PICO Emulator, from the first question to the final. Not tested yet: a headset, and the class part with a
   real voice.

## Session — 2027-01-01: the student model learns from Quill

**Developer prompt:** "train the knowledge-tracing model and incorporate the skill into it too", and later "do not stop until i say stop".

**What the agent did:**

1. Read the tutor skill again as a description of evidence: a placement, narrower questions, hints, reviews without warning, and
   levels that need answers from memory. Until then the student model heard only Quill's first tries, as smart practice.
2. Gave the model eight new kinds of answer, one for each of those moments, and had the app send every answer with its kind.
3. Ported Quill's rules to Python line by line and checked the port against the app's own tutor tests, then simulated 24,000
   learners who study Calculus 1 with Quill. Right after an explanation a learner can often repeat it without knowing it; the
   simulation has that, because it is what makes a right answer there worth less.
4. torch could not be installed in the cloud machine, so it wrote the trainer again with JAX, and trained on 120,000 learners.
5. The first round trusted a right answer right after an explanation too much, and three new tests caught it. The second round
   gave each kind of answer its own weight in the counts and a loss on the skill being asked; it is closer to what learners know
   after every kind of answer than the model before, and all 710 tests pass.
6. Had Quill read the model in Calculus 1: where unasked skills start, which skill a review takes, whether a 4 is earned yet, and the
   chance of passing the final.
7. Tried three more ideas and kept one: a 4 that the model doubts waits for one more question, not two, because every extra
   question made some simulated learners give up. A fast track for strong learners and a model twice as wide didn't pay.
8. Made the simulators, the trainer and the app work for any course of story mode, and trained a model for each of the other
   eight courses, so Quill reads along in all nine. Tests: 734 of 734 pass without Unity. Not tried yet: Unity's own test run,
   the emulator and a headset.

## Session — 2027-01-01: the student model against real students' answers

**Prompt:** the coordinator's suggestion, under "do not stop until i say stop": check the model on real student answers.

**What the agent did:**

1. Took the public ASSISTments 2009-2010 skill builder data (4,027 students, 282,927 answers), whose terms allow analysis but
   not passing it on, so it stays out of the repository (`real_data.py` takes its path).
2. Compared the app's kind of model with five baselines over 5 folds of held-out students: it beats plain knowledge tracing
   (AUC 0.758 against 0.741) and ties performance factors analysis with question difficulty (0.761).
3. Fitted the same statistics to the simulator and found its answers said too little about the next one; set three rates
   against the real answers (wider per-skill gaps, rarer slips, less learning from the feedback after a wrong answer).
4. Simulated Calculus 1 again and retrained its model: error against hidden knowledge 0.109, was 0.121, on the new learners,
   and as good as before on the old ones.
5. With the new learners, the model's reviews cost about 8% of units passed for deeper knowledge, so the rules pick the
   reviews again (`TutorSession.ModelPicksReviews`, off). Tests: 736 of 736 without Unity.
6. On tom's PC: 860 of 860 Unity tests on the commit before, two lessons with Quill in the PICO Emulator, and a 29-second
   1080x1920 demo video.
7. Retrained the other eight courses' models with the new rates: errors 10% to 12% smaller on the same held-out learners.
8. Merged main (the phone version) into the branch: 752 of 752 tests without Unity.
