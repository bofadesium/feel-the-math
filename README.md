# Feel the Math

**Learn calculus with your body before you see a formula.** Feel the Math is a VR math app for PICO headsets, built in
Unity. You walk a graph, ride a slope, stack blocks into an integral and explain ideas to a class, and the formulas come second.

Built for the [Build with AI – PICO Space Program](https://picospaceprogram.devpost.com/) hackathon, **Unity track**. It runs
in the official **PICO Emulator**; no headset needed. **Judges:** go to [Install and run](#install-and-run-judges-start-here).

| On the menu | What you do |
| --- | --- |
| [Story mode](#story-mode-the-dark-observatory) | Repair an old observatory by passing nine courses, from Pre-calculus to Applied Electromagnetism |
| [Lines in your hands](#pre-calculus-lines-in-your-hands) | Tilt a ramp, ride a slope, match lines, and stand inside a graph |
| [Calculus in your body](#calculus-in-your-body) | Walk, drag, stack and spin your way to the four big ideas, in about 6 minutes. **New here? Start with this one** |
| [Real-world math](#real-world-math) | Change the numbers of a walk, a braking car, a box, a tank and a medicine |
| [Teach the class](#teach-the-class) | Explain a concept to fifteen students, who ask about what you left out |
| [3D graphing calculator](#3d-graphing-calculator) | Type or say a graph, turn it in your hand, then step inside it |
| Three courses | [Pre-calculus](#pre-calculus-lines-in-your-hands) (6 units), [Calculus 1](#the-full-calculus-1-course) (8 units) and [Calculus 2](#the-calculus-2-course) (6 units), with practice, quizzes, unit tests and final exams |

Two small AI models run on the device, offline: [one estimates what you know](#a-trained-student-model-that-adapts-to-you) and
one hears which ideas are in your explanation.

## Install and run (judges start here)

See **[TESTING.md](TESTING.md)** for step-by-step testing instructions. Short version:

1. Download `FeelTheMath.apk` from the latest [GitHub release](../../releases).
2. Start the PICO Emulator and install it:
   ```
   adb install -r FeelTheMath.apk
   ```
3. Launch **Feel the Math** from the emulator's app library (package `com.bofadesium.feelthemath`).
4. Start with **Calculus in your body**. To see any unit, unit test or final exam right away, press **Open every unit** at the
   bottom left of the menu.

> **The latest release is still 0.4.0.** It has Calculus in your body, Calculus 1 and 2, the student model and the 3D graphing
> calculator. Story mode, the lecture hall, Pre-calculus, Real-world math, Teach the class, Step inside, offline speech and
> **Open every unit** are newer: until the next release, [build from source](#build-from-source) to try them. The
> [changelog](CHANGELOG.md) has the details.

## Controls

| Action | PICO controller | PICO Emulator | Unity Editor |
| --- | --- | --- | --- |
| Point | Aim the controller ray | Mouse | Mouse |
| Press a button / grab and drag | Trigger | Left click / hold | Left click / hold, or T |
| Next step | A | Delete | Space or Enter |
| Back | B | Space | Backspace |
| Walk | Left stick | W A S D | W A S D |
| Turn your head | Move your head | Right-drag | - |
| Nudge the current lesson's value | Right stick | Drag with the mouse instead | Arrow keys |
| Twist (spin step) | Roll your wrist while holding the trigger | Drag up / down instead | Q / E |
| Type an answer | Point at the keypad and pull the trigger, or press **Speak** | Click the keypad | Type; Enter submits; Tab presses the pointed button |
| Exam: next / previous question | Buttons on the board | Buttons on the board | Page Down / Page Up |

The emulator turns the PC's mouse and keys into a controller, so typing on the PC keyboard never reaches the app there.
While you type an answer, take a quiz or test, or explain something to the class, **B** (Space in the emulator) doesn't leave,
so no work gets lost. Point at **Back** on the panel instead, or at **End here** in Teach the class.

[TESTING.md](TESTING.md) shows the two view settings that make clicks land where the mouse points. Without a
controller, the app points with your gaze and takes the Editor's keys from a connected keyboard.

## What you can do

### Calculus in your body

You do four things, and after each one a quick **check-yourself question** (pick an answer, or point at the curve) gives
instant feedback and lets you retry:

1. **Walk** toward and away from a board while your distance-over-time graph draws itself live. The orange tangent
   at the newest point is your speed, and a second graph plots it: *speed is the slope of position*.
2. **Drag a point along a curve** with your controller. A tangent line and a rise-over-run triangle ride along, and
   everywhere you drag, you draw the slope curve yourself: *that's the derivative*.
3. **Stack blocks under a curve.** Each trigger pull splits every block in two, and the total block area closes in
   on one number: *that limit is the integral*.
4. **Roll a curve around an axis** with your hand and watch it sweep out a 3D solid while the volume fills in:
   *a solid of revolution, V = π∫r(x)²dx*.

You stand at the front of a **university lecture hall**. The screen is a chalkboard, your pointer is a piece of chalk, and
the last two pages you were on stay readable on sliding chalkboards to your right. Outside the windows, the hills are a
green grid.

| Speed is a slope | The derivative | The integral | A solid of revolution |
| --- | --- | --- | --- |
| ![Live position and speed graphs](docs/screenshots/2-speed-is-a-slope.png) | ![Tangent line and the slope curve](docs/screenshots/3-tangent-derivative.png) | ![64 blocks under a curve](docs/screenshots/4-blocks-integral.png) | ![Curve swept into a solid](docs/screenshots/5-spin-solid.png) |

| Check: speed | Check: flat tangent | Check: blocks | Check: volume |
| --- | --- | --- | --- |
| ![Speed question](docs/screenshots/6-quiz-speed.png) | ![Point where the slope is zero](docs/screenshots/7-quiz-flat-tangent.png) | ![Over- or underestimate](docs/screenshots/8-quiz-blocks.png) | ![Doubling the radius](docs/screenshots/9-quiz-volume.png) |

*Screenshots from the official PICO Emulator 6.3.1 (Calculus in your body).*

### Story mode: The Dark Observatory

**Story mode**, first on the menu, turns nine courses into a game. The old observatory on the hill has been dark for thirty
years, and each course you finish repairs one part of it, on a small 3D model in front of the board.

| Difficulty | Grade for every exam | Passes per topic | Courses |
| --- | --- | --- | --- |
| Easy | 70% | 5 | Pre-calculus, Statistics, Calculus 1 |
| Medium | 80% | 4 | Calculus 2, Calculus 3, Linear Algebra 1 |
| Hard | 90% | 3 | Linear Algebra 2, Differential Equations, Applied Electromagnetism |

- **Study for as long as you like.** Each of the 54 topics has its ideas, worked examples, practice and a page of words. After 50
  minutes of studying, **Next** leads to a **doodle board** for a 10-minute break, and then back to where you were.
- **Take the exams when you feel ready,** in any order: multiple choice, short answers, and a **verbal exam**, in which you
  explain an idea, two words and a use of the math to the class, out loud or typed. Pass all three and the next topic opens.
- **A failed exam uses up a pass.** Fail without one left, and that topic starts over with new passes. Your credits and the
  topics before it stay.
- **A right answer earns 10 credits, a hint costs 30.** A hint crosses out a wrong choice, shows how a question is done with
  the answer left out, or gives you a missing idea with gaps in it.

**Learn with Quill**, on every topic's page, is another way to study: a tutor who asks instead of explaining.

- **First, 3 to 5 questions from easy to hard** find out where you stand. Then you get a **skill map**: one skill for each lesson
  of the topic, each from 0 ("new") to 5 ("could teach it"). You choose the skill, the pace and the goal, 4 or 5.
- **A wrong answer leads to a simpler question,** then to a hint with gaps, and only after that to the solution. Another question
  about the same idea follows right away. **Just tell me** explains at once and leaves your level as it is.
- **Professor Quill doubts answers, right or wrong:** "Are you sure? Somebody else says something different." Stay with yours, or change it.
- **Levels are earned:** two right answers, at least one from memory. For a 4, both without help. For a 5, you keep an answer that
  was doubted, and then explain the skill to the class. Skills from before come back without warning, and a miss lowers them.
- **When every skill is at the goal, final questions** cover all of it. They don't replace the three exams.

Everything is saved after each answer. The tutor is made of rules and the questions of the lessons; no language model is needed.
The [student model](#a-trained-student-model-that-adapts-to-you) reads along, in every course (each has a model of its own): the skills the placement didn't
ask about start where it puts them, a 4 waits until it agrees, and before the final
it gives your chance to pass and can offer your weakest skill once more. The skill map shows its estimate beside each level.

The verbal exam listens for key ideas by their words; eight Calculus 1 concepts also use the trained model of **Teach the
class**. It can miss a good answer in unusual words. It was only tried with answers written for the tests, not with
learners. All the numbers are in [StoryRules.cs](Assets/FeelTheMath/Scripts/Learning/Story/StoryRules.cs) and
[StoryBook.cs](Assets/FeelTheMath/Scripts/Learning/Story/StoryBook.cs).

### Real-world math

Under **Start here** on the menu, **Real-world math** has five situations where you change the numbers and watch what happens:

| Situation | You change | The math |
| --- | --- | --- |
| Walk it | Where you stand, by walking | Displacement, velocity and acceleration, live |
| Stop the car | Speed, brakes, reaction time | The area under velocity is distance |
| Fold a box | The cut and the size of the sheet | The biggest volume is where dV/dx = 0 |
| Fill a tank | The tap | The integral of a flow is an amount |
| Time the doses | Dose, hours between doses, half-life (made-up numbers) | A geometric series levels off |

### Teach the class

Richard Feynman's way to find out whether you understand something: explain it, in plain words, to people who don't know
it. Under **Start here** on the menu, **Teach the class** turns you round to face fifteen students in the lecture hall.

1. **Pick one concept** out of eight, such as limits, derivatives, the chain rule or integrals.
2. **Explain it** without formulas: press **Speak** and talk, type on the lectern's keyboard, or pick ready sentences (some
   are wrong, some say nothing). While you speak or type, students nod when an idea comes across, and the words that did it
   turn green.
3. **Find the gap.** When you're done, a student raises a hand and asks about what you left out, or about a mix-up.
4. **Back to the source.** If you don't know, the board explains just that idea, with a moving picture. Then you explain it
   again, simpler.

At the end the **knowledge-tracing model** answers "Do you understand it?", with its estimate before and after: yes from 70%,
almost from 50%, and never yes while an idea is missing or a mix-up stands. Two small models run on the headset, offline:
one hears which key ideas your words contain ([Tools~/ExplainModel](Tools~/ExplainModel/README.md)), and the student model
below counts each idea as an answer.

Plain words work best, but the class also follows the way a textbook says it, such as "the derivative of the outside
times the derivative of the inside". It doesn't follow every wording. In a test with 96 answers that AI agents had
written and it had never seen, it accepted 40 of the 48 right ones when typed and 39 when a computer voice spoke them,
and 2 of the 48 that miss the point either way. "Hmm, I'm still not sure" can therefore also mean: say it another way.

The students' questions are read out if the device has a voice, and always stand in a speech bubble; the PICO Emulator has no
voice. No real learner and no real headset has tried this lesson yet.

**Talking with the class.** With Hugging Face's [speech-to-speech](https://github.com/huggingface/speech-to-speech) running on
your PC, a student answers out loud to what you just said, and you simply answer back: a pause ends your answer. The app's own
models still decide which ideas came across and what is asked next, so the lesson and your result are the same without it.
[Tools~/ClassVoice](Tools~/ClassVoice/README.md) has the start script. While it runs, what you say to the class goes to your PC,
over the emulator's own connection or a USB cable, and nowhere else.

### Speak instead of typing

The app brings its own speech recognizer, [Vosk](https://github.com/alphacep/vosk-api) with a small model for American
English. It runs on the headset, without a network, and no sound is stored or sent (only [talking with the class](#teach-the-class) uses your PC, if you set that up). You can use it to explain a concept to
the class, to answer a question, and to say what the graphing calculator should draw. The first time, Android asks whether
the app may use the microphone. **Speak also works in the PICO Emulator,** which passes the PC's microphone on.

- **For answers and graphs,** say it as you would to a classmate: "two and a half", "x to the three halves", "the slope is
  four". For a bracket, say "the quantity", as in "two x over the quantity x squared plus one". It appears in the answer box
  as a formula, so you can check it before you submit. Two computer voices read out the 230 different answers of both
  courses. In wordings that it had never met, 93% came out right, and 98% in those it was tuned with.
- **For explanations** it writes down any words. Of what the computer voices said, it got about one word in seventeen wrong.
- It adds about 45 MB to the app. It takes about 170 MB of memory from the moment you face the class or first press
  **Speak**, and some 30 MB more for every minute of an explanation.

So far only computer voices have spoken to it; a real voice in a real room will be harder. If it can't start, the app uses
the device's own recognizer, which may need the network, and if there is none, you type.

### Pre-calculus: Lines in your hands

A course **before** Calculus 1, aimed at the gap that sinks many first-year students: arriving at calculus without
the pre-calc it leans on. Unit 1, *Lines and rate of change*, is hands-on first:

1. **Build a ramp.** Drag the ends of a line to slopes 2, -1/2 and 0, and a ramp in front of you tilts to match.
2. **Ride the slope.** Predict which slope is faster, then ride a big version of each in a little car with the ball
   rolling just ahead of you. Steeper is faster; flat goes nowhere. (Prefer not to move? **Watch** from the side.)
3. **Match lines** with m and b sliders, and **walk the graph**: your walking speed is the slope.
4. **Squeeze a secant into a tangent** on a hill, then open the same hill in the [3D graphing calculator](#3d-graphing-calculator).
5. **Step inside the graph.** The hill grows to the size of a room and you stand on it: walk up to P, read your height
   and slope on the panel, follow the arrow uphill, and drop balls to watch which way is down.

Then come quizzes, a unit test and the **Calc 1 readiness check**. **Lines in your hands**, on the menu, plays the
hands-on steps back to back. Five more units follow, without hands-on steps so far: functions, algebra, polynomials,
exponentials and logs, and trig. The ideas behind it are in the
research notes on [teaching methods](docs/research/teaching-methods.md) and [VR design](docs/research/vr-design-guide.md).

### The full Calculus 1 course

The right side of the menu has a tab for each course. **Calculus 1** is a course map of 8 units:

| # | Unit | Hands-on step |
| --- | --- | --- |
| 1 | Limits and continuity | Approach a hole in a graph from both sides |
| 2 | Derivatives: definition and basic rules | Drag a tangent along a curve |
| 3 | Derivatives: chain rule and other advanced rules | |
| 4 | Applications of derivatives | Walk your own position graph, and your velocity and acceleration |
| 5 | Analyzing functions | Point at the relative maximum; fold a box |
| 6 | Integrals | Split blocks into an integral; fill a tank |
| 7 | Differential equations | Plant seeds in a slope field |
| 8 | Applications of integrals | Spin a curve into a solid; stop a car |

- **Mastery gates progress:** a unit opens only when you have mastered the one before it, which means 80% or more on
  its unit test. **Open every unit** on the menu lifts that, for looking around; scores stay as they are.
- **Inside a unit:** an overview; for each section, the idea plus a worked example, then a practice question you must
  get right to go on; short scored quizzes along the way; then the unit test. A **Test** button lets you test out of
  a unit you already know.
- **Course challenge:** a final exam that opens once all 8 units are mastered.
  - 24 questions, 3 from each unit, with a 45-minute timer and no feedback until you submit. 70% passes.
  - Every answer is **typed** (on-board keypad) or [spoken](#speak-instead-of-typing). There is no multiple
    choice.
  - Answers are graded by meaning, so `3 + 2x`, `2*x+3` and "two x plus three" all count.

### A trained student model that adapts to you

The course carries a small **AI model trained to make studying easier**. It watches every answer you give (practice,
quizzes, unit tests, the exam, each idea you explain to the class, and every answer to Professor Quill, with its kind) and estimates, for each of the 52 sections, how likely you are to get a fresh
question right. It runs on the headset, offline, in well under a millisecond per answer, and nothing leaves the
device.

- **Pass chance** on the course map: the model's chance that you'd master each unit test if you took it now.
- **Smart practice** (button on the course map): 10 questions at a time from the sections the model rates lowest.
  When a section is rated under 50%, its idea and worked example come back on the board before the question.
  After each answer you see the section's estimate move, for example "48% -> 61%".
- **What the model thinks you know**: one coloured block per section, orange to green, with the pass chance per unit.
- **Where you are** at the end of a unit names your two weakest sections.

How it was trained: deep knowledge tracing (a GRU neural network) on 96,000 simulated learners who play the real
course, about 14 million answers; 36,000 of them also explain concepts to the class. Because the learners are simulated, it
learns not only from right and wrong answers but also from each answer's true chance of being right and from what each
learner really knows. When that was new, it made the skill estimates about 19% more accurate than training on right and
wrong alone. On learners it never saw, the model before **Teach the class** predicted the next answer better than the
standard baseline (AUC 0.683 against 0.658 for performance factors analysis); the present one does no worse on the same
learners. It predicts the chance of passing a unit test with a mean error of 7 points (correlation 0.88 with
the learners' hidden knowledge). There are no real-learner logs yet, so these numbers come from simulation; the app
saves your answers on the device in the training format, so real data can retrain it later. Details, honest limits
included, are in [Tools~/StudentModel](Tools~/StudentModel/README.md).

### 3D graphing calculator

Under **Start here** on the menu, **3D graphing calculator** is a free-play tool for graphing in VR:

- Type a line on the keypad, or press **Speak** and say it, then press **Graph**. Up to 4 graphs,
  each in its own colour.

  | Type | You get |
  | --- | --- |
  | `z = x^2 - y^2` or just `x^2 - y^2` | A surface over the floor plane |
  | `y = sin x` | A curve lying on the floor plane (z = 0) |
  | `(cos t, sin t, t/4)` | A curve through space, for t from -2π to 2π |
  | `(1, 2, 3)` | A point |

- **Sliders:** any other letter, such as `a` in `z = a sin(x) cos(y)`, becomes a slider with - and + buttons.
- The graph floats in a metre-wide cube straight ahead. **Grab it with the trigger and drag to turn it**, use the right stick,
  the Turn and Tilt buttons, or Spin, or just walk around it. Zoom changes the range from ±1 to ±50.
- **Point at a surface** to read x, y and z there, and the slope along x and along y (the partial derivatives).
- **Step inside** makes the graph as big as a room and stands you on its first surface. Walk over it, and drop balls to see
  which way is down. **Back** on the panel brings you back to the board.
- Equations such as `x^2 + y^2 + z^2 = 9` aren't graphed yet; the calculator suggests solving for z instead.

### The Calculus 2 course

Press the **Calculus 2** tab on the menu for the second course: 6 units with the same mastery rules, test-out
buttons and a typed final exam (18 questions, 3 per unit). It doesn't need Calculus 1 to be finished. The
[lesson plan](Assets/FeelTheMath/Scripts/Learning/Calculus%202/LESSON_PLAN.md) lists every section.

| # | Unit | Hands-on step |
| --- | --- | --- |
| 1 | Integrals review | Split blocks into an integral |
| 2 | Integration techniques | |
| 3 | Differential equations | Plant seeds in a slope field |
| 4 | Applications of integrals | Walk your own position graph; spin a curve into a solid |
| 5 | Parametric equations, polar coordinates, and vector-valued functions | **Throw a ball into a basket** along x(t), y(t) |
| 6 | Series | **Add up a series term by term**; time the doses of a medicine; **build sin x from Taylor polynomials** |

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

Math, course, model, speech, ride, graphing and phone tests (753) run without Unity (`dotnet test "Tools~/MathsTests"`) and as Unity EditMode
tests (`FeelTheMath.Tests.EditMode`). There, 129 more open every screen of every lesson and check the text, the lines, the keypad,
the lecture hall, the ride, walking on a graph and long speech. To try later units without mastering earlier ones, press
**Open every unit** on the menu.

### On an Android phone, without a headset

**Feel the Math > Build Phone APK** makes the same lessons for an ordinary phone with Android 10 or newer:

```powershell
unity build . --target Android --execute-method FeelTheMath.EditorTools.PhoneBuilder.BuildApk --output Builds/FeelTheMath-phone.apk --android-export-type apk
```

The lesson's text is a column on the left; the board and the 3D objects fill the rest of the screen.

| On the phone | What it does |
| --- | --- |
| Tap a button, drag a point or a slider | One finger is the pointer and its trigger |
| Drag a 3D graph | Turns it |
| Two fingers | Pinch to zoom, drag to look around; **Fit** goes back to the whole lesson |
| **Lesson** / **Calculator** | Opens and closes the left column |
| **Zoom to keys** | Brings the keypad close enough for a thumb, also in the 3D graphing calculator |
| Round stick, bottom right | Walks, or moves x closer; only in the lessons that need it |

It has its own app id (`com.bofadesium.feelthemath.phone`), so it installs beside the PICO app, and the PICO app is built as before.
The phone code runs only with `FTM_PHONE`, which only this build sets. Status: all tests pass, and it was
tried as a flat window in the PICO Emulator; it has not run on a phone yet.

## How it's built

```
Assets/FeelTheMath/
  Scripts/Maths/      Pure C# calculus (derivative, Riemann sums, Simpson, volumes, slope from samples). No Unity.
  Scripts/Learning/   Pure C# learning layer. No Unity.
                        MathExpression (parser), SpokenMath (speech to maths, with HeardWords for what a recognizer
                        mishears and what people leave out), AnswerKey (grading by meaning),
                        Course / CourseProgress (units, question pools, mastery rules), Calc1/ (the 8 units' content),
                        Calculus 2/ (the 6 units' content and LESSON_PLAN.md),
                        Precalc/ (the 6 units' content, the lessons' graphs, and SlopeRide: the numbers of the ride).
                        Statistics/, Calc3/, LinearAlgebra/, Odes/, Electromagnetism/ (the courses of story mode).
                        Story/ (story mode's rules, progress, study clock, exams, hints, the tutor (TutorSession), and Talk/:
                        scenes, words and verbal questions of every topic).
                        StudentModel (the trained knowledge-tracing model, its saved answer history, smart practice).
                        ExplainModel (hears the ideas in an explanation), Explanation (what the class asks, and what counts).
                        Graphing/GraphEntry (reads a graph line: surface, curve, space curve or point, with sliders),
                        Graphing/SurfaceMesh (a surface's triangles, cut along the cube where it leaves it),
                        Graphing/SurfaceMotion (walking on a surface, and balls that roll down it).
                        Phone/ (what fingers mean, how the picture frames a lesson, and the phone's words for the controller's).
  Scripts/Runtime/
    Phone/            The phone app's screen: the left column, the camera, the flat buttons and the round stick.
    Core/             App shell: lesson runner, module and course catalog, input (controller / mouse / gaze),
                      board, plots, UI.
                        Assessment: AnswerPad (keypad and speech), QuestionView, practice and quiz steps, ExamStep.
                        MasteryCourse: turns a course's units into lesson steps, unit tests and the exam.
                        SpeechToText: the app's own recognizer, else Android's; Windows dictation in the Editor.
                        OfflineSpeech runs the own one on a thread of its own, VoskEar calls its library.
                        LongSpeech listens on through pauses; TextToSpeech reads the students' questions out.
                        Tutor (runs the student model, saves answers), SmartPracticeSteps (skill report, smart practice).
                        LectureHall (the hall and the land outside, built in code), RoomLights (the ceiling lamps),
                        SlidingBoards (the last two pages), ComfortView (darker edges while you're moved, and fades).
    Lessons/Calculus/ Lesson one: MotionGraphStep, TangentStep, IntegralStep, RevolutionStep, CheckYourself.
                      The course: Calc1CourseModules, LimitApproachStep, SlopeFieldStep.
    Lessons/Calculus 2/ Calc2CourseModules, ThrowStep, PartialSumsStep, TaylorStep.
    Lessons/Real world/ RealWorldModule (the list), WalkStep, StopTheCarStep, FoldABoxStep, FillATankStep, TimeTheDosesStep.
    Lessons/Teach the class/ TeachStep (the lesson), Lectern, Students, SourcePicture (a moving picture per concept).
    Lessons/Story/    Story mode: the map, a topic's desk, the study pages, the lesson with the tutor, the three exams, the
                      doodle board and the observatory.
    Lessons/Precalc/  Lines in your hands and the course: SlopeRampStep, RideTheSlopeStep, LineMatchStep, WalkTheGraphStep,
                      SecantStep.
    Lessons/Graphing/ The 3D graphing calculator: GrapherStep (board, keypad, sliders), GraphSpace (the 3D cube),
                      GraphWorld (Step inside).
  Editor/             One-click setup, the APK build entry point, and the manifest step for the microphone.
  Resources/StudentModel/  The trained model's weights (JSON, 400 KB).
  Resources/ExplainModel/  The model that hears explanations (JSON, 1.3 MB).
  Resources/Speech/   The licenses of the speech recognizer.
  Plugins/Android/arm64-v8a/  The speech recognizer, libvosk.so from the Android package of Vosk 0.3.75.
  Tests/EditMode/     NUnit tests for the math, the answer checker, mastery rules, every course question, the
                      student model (it must match the Python reference to 1e-4), and what is on screen (ScreenTests,
                      PrecalcScreenTests).
Assets/StreamingAssets/  The recognizer's model of American English (zip, 41 MB), unpacked on the device the first time.
Tools~/StudentModel/  Python: the learner simulator, training (JAX, PyTorch), policy evaluation, and the reports.
Tools~/ExplainModel/  Python: the practice explanations, training (PyTorch), and the report.
Tools~/CourseExport/  Writes the course structure as JSON for training.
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

Write the units with the `Learning` types: sections with an idea, an example, practice and a question pool, plus an
exam pool for each unit. Then subclass `MasteryCourse`, pass it the content and any hands-on steps keyed by
(unit, section), and mark it `[Course]`; `Calc2MasteryCourse` is the whole of it, and `PrecalcMasteryCourse` also renames its
exam. The menu gives every course a tab and draws its course map, mastery locks and final exam.

### Roadmap

Pre-calculus, Calculus 1 and Calculus 2 are done, and story mode has six more courses to read and practise. The menu lists the
3D lessons that come next, each tying a course to something you do:

- **Calculus 3**: walk a hilly surface; the steepest way up is the gradient. (**Step inside** a 3D graph for a first taste.)
- **Differential equations**: RC circuits you can touch (dV/dt = −V/RC).
- **Linear algebra**: grab basis vectors and warp the room, then train a tiny neural net by hand.
- **Physics 1 & 2**: springs and swings; electric fields around your hands.
- Later: analyse your own running from headset tracking.

## Built with AI

This project is built with an AI coding agent (Claude Code) driving the PICO CLI: project creation from the PICO
Unity template, PICO knowledge-base lookups, builds and emulator tests. See **[AI_LOG.md](AI_LOG.md)** for the tools,
the prompts and what the agent did at each step. On the Pre-calculus branch, a second agent (Codex) did research and wrote two
of the lesson parts.

## Also in this repository

[Sunny Backyard](Assets/SunnyBackyard/README.md) is a separate prototype, a small trash-sorting game. It builds as its own
APK and isn't part of Feel the Math.

## License

[MIT](LICENSE). Third-party packages (PICO Unity SDK, Unity packages) keep their own licenses. The word vectors of the model
that hears explanations were made from those of Gemma 4 12B by Google
([Apache 2.0](Assets/FeelTheMath/Resources/ExplainModel/gemma-4-license.txt)). The speech recognizer is Vosk 0.3.75 with its
model `vosk-model-small-en-us-0.15`, both by Alpha Cephei under Apache 2.0; the libraries inside it have licenses of their own
([all of them](Assets/FeelTheMath/Resources/Speech/vosk-license.txt)).
