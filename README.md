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

*Screenshots from the official PICO Emulator 6.3.1.*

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

Math tests run without Unity (`dotnet test "Tools~/MathsTests"`) and as Unity EditMode tests
(`FeelTheMath.Tests.EditMode`).

## How it's built

```
Assets/FeelTheMath/
  Scripts/Maths/      Pure C# calculus (derivative, Riemann sums, Simpson, volumes, slope from samples). No Unity.
  Scripts/Runtime/
    Core/             App shell: lesson runner, module catalog, input (controller / mouse / gaze), board, plots, UI.
    Lessons/Calculus/ The first module: MotionGraphStep, TangentStep, IntegralStep, RevolutionStep,
                      and CheckYourself (the question after each, built on Core's reusable ChoiceQuizStep / PointQuizStep).
  Editor/             One-click setup and the APK build entry point.
  Tests/EditMode/     NUnit tests for the math.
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

### Roadmap

The menu already lists what comes next, each tying a course to something you do:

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
