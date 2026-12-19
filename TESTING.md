# Testing Feel the Math

No headset needed. These steps install the release APK in the official PICO Emulator and walk through the
6-minute lesson.

## 1. Set up the emulator

1. Install the PICO CLI and the PICO Emulator as described at <https://picospaceprogram.com> (PICO Emulator 6.x).
2. Start the emulator and check that it shows up:
   ```
   adb devices
   ```

## 2. Install the app

1. Download `FeelTheMath.apk` from the latest release of this repository.
2. Install and launch it:
   ```
   adb install -r FeelTheMath.apk
   adb shell monkey -p com.bofadesium.feelthemath -c android.intent.category.LAUNCHER 1
   ```
   or open **Feel the Math** from the emulator's app library.

## 3. Walk through the lesson

The app opens on a menu board. Point the controller ray at **Calculus 1: Calculus in your body** and pull the trigger.
A panel on your left shows what to do in each step; the **Next** button turns green when you've done it.

| Step | What to do | What you should see |
| --- | --- | --- |
| Welcome | Press Next (A / Space) | The controls |
| Speed is a slope | Walk (left stick / W and S) toward the board, stop, walk back | Top graph draws your distance live; the orange tangent tilts with your speed; bottom graph plots the speed |
| The slope at a point | Hold the trigger on the top graph and drag left / right (or right stick) | Tangent line and rise/run triangle follow the point; the slope curve is drawn below; at 70% explored the true derivative appears for comparison |
| Blocks become an integral | Pull the trigger (or right stick up) to split the blocks | Blocks stack up under the curve; the total area list on the right closes in on the true area |
| Spin a curve into a solid | Point at the curve in front of you, hold the trigger and drag up / down (or right stick / Q, E) | The curve rolls around the white axis and sweeps a purple solid; volume so far fills toward the full solid |
| Check yourself (after each of the four steps above) | Point at an answer and pull the trigger (or press 1 / 2 / 3). In the flat-tangent check, point at the curve itself | A wrong answer explains why and greys out; the right one turns green with the reason, and the readout says how many tries it took |
| What you just felt | Press Finish | Back to the menu |

## 4. The Calculus 1 course (8 units and a final exam)

On the right of the menu is the **course map**. Unit 1 is open; the others show a lock until the unit before them
is mastered (80% or more on its unit test).

| What to try | What to do | What you should see |
| --- | --- | --- |
| Start a unit | Press **1 Limits and continuity** | An overview, then for each section an idea and worked example, then a practice question |
| Practice | Answer wrong once, then right | A hint after the wrong answer; **Next** stays grey ("Get this right to continue") until you get it right; after 3 misses the answer is shown |
| Type an answer | Use the keypad on the board, or type on the keyboard (Enter submits, Tab presses the button you point at) | The **Reads as** line shows how the answer was understood, e.g. `sqrt(x)/2` |
| Speak an answer | Press **Speak** and say, for example, "two x plus three" | The words appear in the answer box. If the device has no speech service, a message asks you to type instead |
| Hands-on step | In Unit 1, drag toward x = 1 from both sides | The limit (3) is read off while the dot at x = 1 sits elsewhere |
| Quiz | Answer the 3–4 questions | A score with a **Retake with new questions** button. Quizzes don't affect mastery |
| Unit test | Finish the unit, or press **Test** on the course map to test out | Score out of at least 8. At 80% or more the unit is mastered and the next unit unlocks |
| Course challenge | After all 8 units are mastered, press **Course challenge: final exam** | 24 typed questions, a 45-minute timer, a question grid (green = answered), Page Up / Page Down to move. Submit shows the score by unit and lets you review missed questions. 70% passes |
| Reset | Press **Reset progress** twice | Every unit goes back to locked except Unit 1 |

**To skip the locks while testing:** in the Unity scene, select `FeelTheMathApp` and tick **Unlock All Units**.
Every unit and the final exam then open right away.

**Speech-to-text:** on device it uses Android's built-in speech recognizer, which needs a speech service (such as
Google's) and microphone permission. The PICO Emulator and some headsets ship without a speech service. In that
case **Speak** shows "This headset has no speech-to-text service. Type your answer instead." and typing works as normal. In the Unity Editor
on Windows it uses Windows dictation (turn on online speech recognition in Windows privacy settings).

## 5. The 3D graphing calculator

On the menu, under **Start here**, press **3D graphing calculator**. The board shows four graph rows, a keypad, view
buttons and examples; a cube of 3D space floats to your right (turn your head or the view a little to the right).

| What to try | What to do | What you should see |
| --- | --- | --- |
| A surface | Type `z = x^2 - y^2` (keypad or keyboard) and press **Graph** (or Enter) | A blue saddle in the cube, with a darker wire grid. The answer box reads "Reads as: z = x^2 - y^2 (surface)" |
| A curve on the floor | Press the second row (**+ add a graph**), type `y = sin x`, press **Graph** | An orange wave lying on the cube's floor grid |
| A curve in space | Press **Helix** under **Try one** | A spiral climbing through the cube |
| A point | In an empty row, type `(1, 2, 3)` | A small sphere labelled (1.0, 2.0, 3.0) |
| Sliders | Press **Slider wave**, then **+** and **-** next to `a = 1.00` | The wave gets taller and flatter as a changes |
| Turn the graph | Point at the cube, hold the trigger and drag; or the right stick; or **< Turn**, **Turn >**, **Tilt up**, **Tilt down**, **Spin** | The cube turns; the axis letters x, y, z stay readable |
| Read a surface | Point at a surface | A yellow dot on it, and the readout under the board shows x, y, z and the slope along x and along y |
| Zoom | **Zoom out** / **Zoom in** | The axis ends change (±1 up to ±50) and every graph redraws |
| Mistakes | Type `x^2 + y^2 + z^2 = 9` and press **Graph** | Nothing is drawn; the message suggests `z = sqrt(9 - x^2 - y^2)` |
| Delete | Press **x** next to a row | That graph disappears |

While the calculator is open the keyboard types into the answer box, so use the **Next** / **Back** buttons on the
panel (Tab presses the button you point at). Graphs stay until the app closes, so you can leave and come back.

## 6. The student model and smart practice

The model starts knowing nothing about you. Answer some questions first (for example, work through part of Unit 1, or
press **Test** on Unit 1).

| What to try | What to do | What you should see |
| --- | --- | --- |
| Pass chance | After answering questions in a unit, go back to the menu | The unit's row on the course map shows **pass chance NN%** under its status |
| Your skills | Press **Smart practice** (top right of the course map) | One row per open unit: a coloured block per section (orange = not yet, green = solid), "pass NN%", and your three weakest sections |
| Smart practice | Press Next | 10 questions, each from the section the model rates lowest. The panel says why it was picked. Under 50%, the section's idea and worked example come back on the board first (press A for the question) |
| Estimates move | Answer a question | The feedback ends with "Model estimate for this section: 48% -> 61%" (it goes down after a wrong answer) |
| Results | Finish the 10 | How each practised section's estimate moved, and a **10 more questions** button |
| Where you are | Finish a unit | The summary gives the model's pass chance and your two weakest sections |
| Saved | Restart the app | The pass chances are the same (answers are saved on the device) |
| Reset | Press **Reset progress** twice | The model forgets your answers too |

Logcat shows each update, for example `[FeelTheMath] Model: calc1.u1.s3.q0 wrong, calc1.u1.s3 62% -> 55%`.

## 7. Optional: run the tests

```
dotnet test "Tools~/MathsTests"
```

Expected: 145 tests pass. They cover the math (derivatives, Riemann sums, Simpson's rule, volumes of revolution,
speed from samples), the 3D graph reader, the answer checker (typed and spoken maths), the mastery rules, and every
course question in both courses. Each typed answer key is checked against its own answer, and over 80 answers are
verified numerically. The student-model
tests check that the C# model gives the same numbers as the Python one it was trained with, that right answers raise
an estimate and wrong ones lower it, that saved answers rebuild the same estimates, and that smart practice goes for
your weakest section.
