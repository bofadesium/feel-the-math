# Changelog

Newest first.

## Unreleased: speak without a network

- **Speaking now works in the PICO Emulator, and on headsets without a speech service.** The app brings its own recognizer,
  Vosk, with a small model for American English. It needs no network, and no sound leaves the headset. The emulator passes
  the PC's microphone on.
- **Spoken answers come out right more often.** For answers and graphs, the recognizer only expects numbers, letters and the
  ways to say a formula, with or without something like "okay, it's" or "the slope is" in front. In a test with two computer
  voices and wordings that it had never met, 93% of the courses' answers were graded right.
- **Say formulas the way people do.** "Two and a half", "eight pi thirds", "square root of x squared plus nine" and "x plus one
  all over two" are understood, and "the quantity" opens a bracket: "one over the quantity x plus one".
- **The class understands spoken explanations better.** Of 48 right answers in a computer voice, it accepts 40 instead of 29,
  almost as many as typed ones (41). Of 48 that miss the point it accepts 7, as with typed ones (6); before, it was 2.
- **Stop** doesn't throw away what you just said any more, and neither do **Submit** and an exam's **Next** while you speak:
  it comes into the answer box, and you check it.
- Typed answers: "2 1/2" is two and a half (it was read as 21/2), and "1 or 3" and "the limit does not exist" are understood.
- If no sound comes from the microphone, the app says so.
- The app grows from 56 to 101 MB.
- Not tried yet: real voices, and a real headset.
- 170 new tests, which also run without Unity.

## Unreleased: teach the class

- **Explain a concept to a class, in plain words.** This is the Feynman technique: whoever can't explain something simply
  hasn't understood it yet. Press **Teach the class** on the menu, pick one of eight Calculus 1 concepts, and you turn
  round to face fifteen students in the lecture hall.
  - **Explain it** out loud, with the lectern's keyboard, or by picking ready sentences, some of which are wrong or say
    nothing. While you speak or type, students nod when an idea comes across, and the words that did it turn green.
  - **A student asks about your gap:** an idea you left out, or a common mix-up you said.
  - **Go back to the source.** The room turns, and the board explains just that idea, with a moving picture. Then you
    explain it again, simpler.
- **The knowledge-tracing model decides whether you understand it.** Each idea counts as an answer. The results say "Yes,
  you do", "Almost there" or "Not yet", with the model's estimate before and after, and in your own words what came across.
  There is no yes while an idea is missing or a mix-up stands.
- **A new small model listens**, offline on the headset. It hears which key ideas and mix-ups your words contain. Half of its
  practice texts are what a real speech recognizer made of them, mistakes included.
- **The student model was trained again**, on simulated learners who also explain things to the class. Right after an
  explanation its estimate is off by 0.131 on average; the model before it was off by 0.164 without the explanations. For
  learners who never explain anything, it is as good as before.
- **Speak** for as long as you like, pauses included. The students' questions are read out if the device has a voice, and
  always stand in a speech bubble. The PICO Emulator has no voice.
- Not tried yet: a real headset, and real learners. Every learner and every practice explanation so far is made up.
- 77 new tests: 57 for the models and the rules of the conversation, which also run without Unity, and 20 that play the
  lesson and its speech code in Unity.

## Unreleased: real-world math

- **Five real situations to play with**, under **Real-world math** on the menu. Change a number, or move, and the graphs
  and a model in front of you change with it.
  - **Walk it:** you are the moving object. Three graphs draw your displacement, velocity and acceleration as you move,
    two arrows in the room show the last two as they are now, and four goals show how they differ.
  - **Stop the car:** set the speed, brakes and reaction time, and see if it stops before the crossing. The area under
    the velocity graph is the distance.
  - **Fold a box:** cut the corners of a sheet of card to hold as much as you can. The best cut is where the tangent is flat.
  - **Fill a tank:** work the tap. The area under the flow is the water in the tank, and draining counts as minus.
  - **Time the doses:** repeated doses of a medicine add up to a geometric series. Keep it in the safe range.
- The same pages are also in the matching units of Calculus 1 (units 4, 5, 6 and 8) and Calculus 2 (unit 6).
- The menu's buttons are closer together to make room.
- Eleven new tests: six for the math, and five Unity tests that play the situations through.

## Unreleased: lecture hall

- **The lessons now take place in a university lecture hall.** You stand at the front. Five rows of desks and seats rise
  behind you and at your sides, each 30 cm higher than the one before, with two stepped aisles between them.
- **The screen is a chalkboard** in a wooden frame, with an eraser and spare chalk on its ledge. The side panel and the
  calculator's console are slate too, and the letters have a light chalk grain.
- **The pointer is a stick of chalk.** Its tip touches the point you aim at, and the controller holds one as well.
- **Sliding chalkboards keep your last two pages.** When you change pages, the old one slides to the board on your right,
  where you can still read it, and the page before that slides up above it. During quizzes, unit tests, smart practice
  and the final exam both boards are blank, so they can't give an answer away.
- **Windows on three sides** look out on a landscape of green grid lines. Its hills are the surface h = cos(x) cos(z).
- The ceiling lights stay, now nine longer lamps that also light the rows.
- **You can walk a little less far:** 2.6 m back from the start instead of 3 m, and 2 m to the right instead of 2.5 m. The
  desks and the sliding boards stand there now.
- **Still cheap to draw.** The hall is one mesh with the lamps' light stored in it, the landscape is another, and a kept
  page is a picture of the board on a single quad.
- **Boards and buttons keep their brightness** when you start the app facing another way. The scene's light used to stay
  behind when the room turned to face you, which left them dark.
- Thirteen new Unity tests check the hall, its light, the chalk and the sliding boards.

## Unreleased: ceiling lights

- **The lessons now take place in a lit room.** Before, the board stood on a floor in an empty dark space. Nine long
  lamps hang from a ceiling at the heights of a sine wave, cool on the left and warm on the right, and light the
  ceiling, walls and floor.
- **The light moves a little.** The lamps fade up when the app starts, a slow wave of brightness runs through them, and
  they swell for a moment when you complete a step.
- **Graphs and text stay the clearest things in view.** From the start position the lamps hang above the board and the
  3D graph, and the wall behind them is the darkest one.
- **No real-time lights were added.** The lamps' light on the room is worked out once at start and stored in the meshes. The
  room is three meshes, in place of the lit floor plane and its 26 grid lines.
- One new Unity test checks that the lamps stay clear of the board and the graph.

## Unreleased: design fixes

- **3D graphing calculator:** the graph is now the main thing. A cube one metre wide floats straight ahead, seen a
  little from above, over a tilted console with the graph list, keypad, view buttons, sliders and examples.
- **Menu:** nothing runs off the board or the side panel any more. "Coming next" lists subjects only, the side panel
  is much shorter, and no menu text has letters under 2.4 cm.
- **Sharper picture:** 4x anti-aliasing and full render scale on Android (it was off, and 80%). Text is drawn at the
  size it is read at, and grid lines are at least 3 mm wide.
- **Text no longer shows through objects.** A small depth-tested text shader replaces Unity's built-in one. In
  *Spin a curve into a solid* the live volume moved beside the graph, clear of the solid.
- **Pointer:** a small white dot marks what you point at. With head gaze the yellow ray, which covered the graph, is gone.

Fixes from the first run of this version in the PICO Emulator:

- **Curves no longer vanish in the 3D calculator.** `y = sin x` and other smooth curves drew nothing: while a line's
  points are under about 3 mm apart, Unity builds it facing away from you. Lines now keep their points 4 mm apart.
- **Surfaces end in a clean edge.** They are cut exactly where they leave the cube. Before, whole triangles were
  dropped there, which gave `z = x^2 - y^2` a saw-tooth edge. Steep surfaces such as `z = ln x` get extra grid lines
  where they bend.
- **The calculator's keypad can type everything it graphs.** It gained `=`, `z` and `a`, and `a` followed by `sin` now
  means a times sin, not arcsine. An `arc` key on every keypad types arcsin and arctan, which some Calculus 2 answers need.
- **Titles and text fit their panels.** They are measured by their real width, so no title runs off the board or the
  side panel, and no step's text runs under **Back** and **Next**.
- **Hints and guides name controls that work in the emulator.** A click is the trigger, Delete is A (Next) and Space is
  B (Back); typing on the PC keyboard never reaches the app there.
- 57 new tests: 36 for surfaces, and 21 that open every screen in Unity and check the text, the lines and the keypad.

## 0.4.0 — 2026-12-20: a trained student model, a 3D graphing calculator and Calculus 2

### The Calculus 2 course

- **Calculus 2 is a new course of 6 units:** integrals review; integration techniques; differential equations;
  applications of integrals; parametric equations, polar coordinates and vector-valued functions; series. There are
  42 sections and 243 questions, written for this app. The plan is in
  `Assets/FeelTheMath/Scripts/Learning/Calculus 2/LESSON_PLAN.md`.
- **It works like Calculus 1:** an overview, idea and worked example for each section, practice you must get right,
  quizzes, a unit test that needs 80% to unlock the next unit, a Test button to test out, and a typed or spoken
  course challenge (18 questions, 3 per unit, 45 minutes, 70% to pass). It doesn't need Calculus 1 to be finished.
- **Three new hands-on steps:**
  - **Throw it:** aim and throw a ball into a basket. Its path is drawn as x(t), y(t) with the velocity vector, and
    the readout shows dx/dt, dy/dt and the slope dy/dx.
  - **Add it up:** add a series term by term. 1/2 + 1/4 + ... fills a unit square and settles on 1, while the
    harmonic series keeps climbing.
  - **Build sin x:** add Maclaurin terms and watch the polynomial hug the sine curve over a wider stretch.
  - Four Calculus 1 steps come back where their idea does: blocks, slope field, walking and spinning a solid.
- **Menu:** a **Courses** list switches the course map between Calculus 1 and Calculus 2, with each course's mastered
  count. The reset button resets only the course shown.
- The unit, quiz and exam flow moved into a shared `MasteryCourse` class, so a new course is its content plus a short
  subclass. The exam's rules now give the right number of units and questions for each course.
- Every content check now runs for both courses (8 more tests), and 93 Calculus 2 answers are verified by
  an independent computation (numerical integrals, partial sums, Euler steps and RK4 solutions of the differential
  equations).

### A trained student model and smart practice

- **A trained AI model now tracks what you know.** It is a deep-knowledge-tracing network (a GRU with 64 units, plus
  per-section right and wrong counts) trained on 48,000 simulated learners playing the real course, against each
  answer's true chance of being right and each learner's hidden knowledge as well as right and wrong. Every graded
  first answer updates it: practice, quizzes, unit tests, the final exam. It runs on the headset, offline, and your
  answers are saved on the device, with where each was given (practice, quiz, unit test, exam or smart practice).
- **Pass chance** on the course map: the model's chance that you'd master each unit test today.
- **Smart practice** on the course map: 10 questions at a time from your weakest sections, with the idea shown again
  on the board first when a section is under 50%, and each section's estimate shown before and after your answer.
- **What the model thinks you know**: a block per section, orange to green, with a pass chance per unit.
- **Where you are** at the end of a unit now names your two weakest sections.
- **Reset progress** also clears the model's saved answers.
- Every question now has a stable id (such as `calc1.u2.s3.q1`) and a skill key, used by the model.
- New `Tools~/StudentModel` (simulator, training, model comparison, policy evaluation, reports) and
  `Tools~/CourseExport`.
- 10 new tests, including a check that the C# model matches the Python reference to 1e-4.

### A 3D graphing calculator

- **New on the menu: 3D graphing calculator**, a free-play tool next to the first lesson.
  - Type a line on the keypad or keyboard, or say it with speech-to-text, then press **Graph**.
  - `z = f(x, y)` (or just `f(x, y)`) draws a surface; `y = f(x)` a curve on the floor plane;
    `(f(t), g(t), h(t))` a curve through space; `(a, b, c)` a point. Up to 4 graphs, each in its own colour.
  - Any other letter becomes a slider with - and + buttons.
  - The graphs float in a cube to your right. Grab it with the trigger and drag to turn it, use the right stick or
    the Turn, Tilt and Spin buttons, or walk around it. Zoom sets every axis from ±1 to ±50.
  - Point at a surface to read x, y, z and the slope along x and along y there.
  - Clear messages for lines it can't draw yet, such as `x^2 + y^2 + z^2 = 9` (it suggests solving for z).
- 38 new tests for the graph reader.

## 0.3.1 — 2026-12-18: walking stays in the room

Found while playing the whole lesson in the PICO Emulator:

- **Walking (left stick or WASD) no longer goes through the board or off into the distance.** You can walk
  from 3 m behind the start up to 1.3 m in front of the board, and 2.5 m to either side, so the board
  always stays readable.
- **The instruction panel sits more in view** at the start (it was half off the left edge of the view).
- **The spinning solid follows you.** If you walked during an earlier step, it now appears in front of where
  you stand, never inside the board.
- **Q / E spin the solid** without holding the trigger, as the step's instructions say.

## 0.3.0 — 2026-12-17: the full Calculus 1 course, unit by unit, with a typed final exam

- **Calculus 1 is now a course of 8 units:** limits and continuity; derivative definition and basic rules; chain
  rule and other advanced rules; applications of derivatives; analyzing functions; integrals; differential
  equations; applications of integrals. There are 52 sections in all, written for this app.
- **Mastery gates progress.** A unit opens only after the one before it is mastered, which means scoring 80% or more
  on its unit test. Progress is saved on the device.
- **Inside each unit:** an overview; for each section, the idea plus a worked example, then a practice question you
  must get right to go on (a hint after a wrong answer; after 3 tries the answer is shown); short scored quizzes
  along the way that don't affect mastery; then the unit test (one fresh question per section, at least 8) and a
  "where you are" summary.
- **Test out:** each unit on the course map has a **Test** button that goes straight to the unit test.
- **Course challenge (final exam):** opens after all 8 units are mastered.
  - 24 questions, 3 from each unit, drawn fresh on every attempt.
  - Every answer is typed or spoken. There is no multiple choice.
  - 45-minute timer, a grid to jump between questions, and no feedback until you submit.
  - 70% to pass. The results show your score by unit and let you review every missed question.
- **Answers you type or say:** an on-board keypad, the physical keyboard, or **speech-to-text** (Android's speech
  recognizer on device, Windows dictation in the Editor).
  - Answers are graded by meaning, not by spelling: `2x+3`, `3 + 2*x` and "two x plus three" all match.
  - Antiderivatives are accepted with or without `+ C`, and a different constant still counts.
  - Lists such as `-2, 2` are accepted in any order. "DNE", "infinity" and "-inf" are understood.
  - A "Reads as" line shows how your answer was understood before you submit.
- Seven units include a hands-on step:
  - two new ones: approach a hole in a graph from both sides, and plant seeds in a slope field to grow solution
    curves;
  - the lesson-one tangent, motion, block and solid steps, reused in their units.
- New pure C# assembly `FeelTheMath.Learning` with the expression parser, spoken-math reader, answer checking, course
  content and mastery rules. Tests rose from 13 to 87. They check every typed answer key against its own answer and
  verify over 80 answers numerically, independent of the key.
- Text entry no longer triggers the keyboard shortcuts. While typing, **Tab** acts as the trigger.
- The menu now shows the course map (units, status, best scores, the exam) next to the lesson-one intro, with
  **Reset progress**. For testing, tick **Unlock All Units** on the `FeelTheMathApp` object.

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
