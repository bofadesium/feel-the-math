# Feel the Math

**Learn calculus with your body before you see a formula.** Feel the Math is a series of short VR lessons for PICO
headsets, built in Unity. In the first lesson (about 6 minutes) you do four things, and after each one a quick
**check-yourself question** (pick an answer, or point at the curve) gives instant feedback and lets you retry:

1. **Walk** toward and away from a board while your distance-over-time graph draws itself live. The orange tangent
   at the newest point is your speed, and a second graph plots it: *speed is the slope of position*.
2. **Drag a point along a curve** with your controller. A tangent line and a rise-over-run triangle ride along, and
   everywhere you drag, you draw the slope curve yourself: *that's the derivative*.
3. **Stack blocks under a curve.** Each trigger pull splits every block in two, and the total block area closes in
   on one number: *that limit is the integral*.
4. **Roll a curve around an axis** with your hand and watch it sweep out a 3D solid while the volume fills in:
   *a solid of revolution, V = π∫r(x)²dx*.

| Speed is a slope | The derivative | The integral | A solid of revolution |
| --- | --- | --- | --- |
| ![Live position and speed graphs](docs/screenshots/2-speed-is-a-slope.png) | ![Tangent line and the slope curve](docs/screenshots/3-tangent-derivative.png) | ![64 blocks under a curve](docs/screenshots/4-blocks-integral.png) | ![Curve swept into a solid](docs/screenshots/5-spin-solid.png) |

| Check: speed | Check: flat tangent | Check: blocks | Check: volume |
| --- | --- | --- | --- |
| ![Speed question](docs/screenshots/6-quiz-speed.png) | ![Point where the slope is zero](docs/screenshots/7-quiz-flat-tangent.png) | ![Over- or underestimate](docs/screenshots/8-quiz-blocks.png) | ![Doubling the radius](docs/screenshots/9-quiz-volume.png) |

*Screenshots from the official PICO Emulator 6.3.1 (lesson one).*

### The full Calculus 1 course

Past the intro lesson, the menu shows a **Calculus 1 course map** of 8 units:

| # | Unit | Hands-on step |
| --- | --- | --- |
| 1 | Limits and continuity | Approach a hole in a graph from both sides |
| 2 | Derivatives: definition and basic rules | Drag a tangent along a curve |
| 3 | Derivatives: chain rule and other advanced rules | |
| 4 | Applications of derivatives | Walk your own position graph |
| 5 | Analyzing functions | Point at the relative maximum |
| 6 | Integrals | Split blocks into an integral |
| 7 | Differential equations | Plant seeds in a slope field |
| 8 | Applications of integrals | Spin a curve into a solid |

- **Mastery gates progress:** a unit opens only when you have mastered the one before it, which means 80% or more on
  its unit test.
- **Inside a unit:** an overview; for each section, the idea plus a worked example, then a practice question you must
  get right to go on; short scored quizzes along the way; then the unit test. A **Test** button lets you test out of
  a unit you already know.
- **Course challenge:** a final exam that opens once all 8 units are mastered.
  - 24 questions, 3 from each unit, with a 45-minute timer and no feedback until you submit. 70% passes.
  - Every answer is **typed** (on-board keypad or keyboard) or **spoken** (speech-to-text). There is no multiple
    choice.
  - Answers are graded by meaning, so `3 + 2x`, `2*x+3` and "two x plus three" all count.

### 3D graphing calculator

Under **Start here** on the menu, **3D graphing calculator** is a free-play tool for graphing in VR:

- Type a line on the board's keypad or keyboard, or press **Speak** and say it, then press **Graph**. Up to 4 graphs,
  each in its own colour.

  | Type | You get |
  | --- | --- |
  | `z = x^2 - y^2` or just `x^2 - y^2` | A surface over the floor plane |
  | `y = sin x` | A curve lying on the floor plane (z = 0) |
  | `(cos t, sin t, t/4)` | A curve through space, for t from -2π to 2π |
  | `(1, 2, 3)` | A point |

- **Sliders:** any other letter, such as `a` in `z = a sin(x) cos(y)`, becomes a slider with - and + buttons.
- The graph floats in a cube to your right. **Grab it with the trigger and drag to turn it**, use the right stick,
  the Turn and Tilt buttons, or Spin, or just walk around it. Zoom changes the range from ±1 to ±50.
- **Point at a surface** to read x, y and z there, and the slope along x and along y (the partial derivatives).
- Equations such as `x^2 + y^2 + z^2 = 9` aren't graphed yet; the calculator suggests solving for z instead.

Built for the [Build with AI – PICO Space Program](https://picospaceprogram.devpost.com/) hackathon, **Unity track**.
It runs in the official **PICO Emulator**; no headset needed.

## Install and run (judges start here)

See **[TESTING.md](TESTING.md)** for step-by-step testing instructions. Short version:

1. Download `FeelTheMath.apk` from the latest [GitHub release](../../releases).
2. Start the PICO Emulator and install it:
   ```
   adb install -r FeelTheMath.apk
   ```
3. Launch **Feel the Math** from the emulator's app library (package `com.bofadesium.feelthemath`).

## Controls

| Action | PICO controller | Keyboard (Editor / emulator) |
| --- | --- | --- |
| Point | Aim the controller ray | Mouse (Editor) or look with your head (gaze) |
| Grab / press a button | Trigger | T (or left mouse button in the Editor) |
| Next step | A | Space or Enter |
| Back | B | Backspace |
| Walk | Left stick | W A S D |
| Nudge the current lesson's value | Right stick | Arrow keys |
| Twist (spin step) | Roll your wrist while holding the trigger | Q / E |
| Type an answer | Point at the keypad and pull the trigger, or press **Speak** | Type; Enter submits; Tab presses the pointed button |
| Exam: next / previous question | Buttons on the board | Page Down / Page Up |

Every lesson can be finished with a controller, a mouse, or gaze plus keyboard.

## Build from source

Requirements: Unity **6000.3.30f1** (Unity 6.3 LTS) with Android Build Support, the
[PICO CLI](https://picospaceprogram.com), and a Unity license.

```powershell
unity install 6000.3.30f1 -m android --accept-eula
unity open . --build-target Android
```

In the Editor, run **Feel the Math > Set Up Project** once (makes the scene, materials and build settings), then
**Feel the Math > Build APK**. From the command line:

```powershell
unity build . --target Android --execute-method FeelTheMath.EditorTools.FeelTheMathBuilder.BuildApk --output Builds/FeelTheMath.apk --android-export-type apk
```

Math, course and graphing tests (125) run without Unity (`dotnet test "Tools~/MathsTests"`) and as Unity EditMode tests
(`FeelTheMath.Tests.EditMode`). To try later units without mastering earlier ones, tick **Unlock All Units** on the
`FeelTheMathApp` object in the scene.

## How it's built

```
Assets/FeelTheMath/
  Scripts/Maths/      Pure C# calculus (derivative, Riemann sums, Simpson, volumes, slope from samples). No Unity.
  Scripts/Learning/   Pure C# learning layer. No Unity.
                        MathExpression (parser), SpokenMath (speech to maths), AnswerKey (grading by meaning),
                        Course / CourseProgress (units, question pools, mastery rules), Calc1/ (the 8 units' content),
                        Graphing/GraphEntry (reads a graph line: surface, curve, space curve or point, with sliders).
  Scripts/Runtime/
    Core/             App shell: lesson runner, module and course catalog, input (controller / mouse / gaze),
                      board, plots, UI.
                        Assessment: AnswerPad (keypad and speech), QuestionView, practice and quiz steps, ExamStep.
                        SpeechToText: Android SpeechRecognizer, Windows dictation in the Editor.
    Lessons/Calculus/ Lesson one: MotionGraphStep, TangentStep, IntegralStep, RevolutionStep, CheckYourself.
                      The course: Calc1CourseModules, LimitApproachStep, SlopeFieldStep.
    Lessons/Graphing/ The 3D graphing calculator: GrapherStep (board, keypad, sliders), GraphSpace (the 3D cube).
  Editor/             One-click setup, the APK build entry point, and the manifest step for the microphone.
  Tests/EditMode/     NUnit tests for the math, the answer checker, mastery rules and every course question.
```

The project started from PICO's official Unity XR template (`pico-cli project create --sdk-type unity --template picoxr`).
Everything in the room (board, graphs, blocks, the swept solid) is generated at runtime from code, so a lesson is
just C#.

### Adding a lesson module

A module is a class that implements `ILessonModule` and is marked `[LessonModule]`. It returns a list of
`LessonStep`s, each with a title, instructions, a live readout and `Enter` / `Tick` / `Exit`. The catalog finds it by
reflection and adds it to the menu; nothing else needs registering.

```csharp
[LessonModule]
public sealed class RcCircuitModule : ILessonModule
{
    public string Id => "ode.rc";
    public string Title => "Circuits you can touch";
    public string Subject => "Differential equations";
    public string Summary => "Charge a capacitor and feel dV/dt = -V/RC.";
    public int Order => 10;
    public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[] { new ChargeCapacitorStep(), /* ... */ };
}
```

### Adding a course

A course is an `ICourse` marked `[Course]`. Write its units with the `Learning` types: sections with an idea, an
example, practice and a question pool, plus an exam pool for each unit. `Calc1MasteryCourse` shows how to turn them
into steps. The menu draws the course map, the mastery locks and the final exam for any course.

### Roadmap

Calculus 1 is done. The menu lists what comes next, each tying a course to something you do:

- **Calculus 2**: throw a ball; its speed graph integrates into the arc you see.
- **Calculus 3**: walk a hilly surface; the steepest way up is the gradient.
- **Differential equations**: RC circuits you can touch (dV/dt = −V/RC).
- **Linear algebra**: grab basis vectors and warp the room, then train a tiny neural net by hand.
- **Physics 1 & 2**: springs and swings; electric fields around your hands.
- Later: analyse your own running from headset tracking.

## Built with AI

This project is built with an AI coding agent (Claude Code) driving the PICO CLI: project creation from the PICO
Unity template, PICO knowledge-base lookups, builds and emulator tests. See **[AI_LOG.md](AI_LOG.md)** for the tools,
the prompts and what the agent did at each step.

## License

[MIT](LICENSE). Third-party packages (PICO Unity SDK, Unity packages) keep their own licenses.
