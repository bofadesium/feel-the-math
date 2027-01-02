# Testing Feel the Math

No headset needed. These steps install the release APK in the official PICO Emulator and walk through the
6-minute lesson.

## 1. Set up the emulator

1. Install the PICO CLI and the PICO Emulator as described at <https://picospaceprogram.com> (PICO Emulator 6.x).
2. Start the emulator and check that it shows up:
   ```
   adb devices
   ```
3. In the emulator window, open the settings (the hexagon on the left toolbar) and choose **Debugging**. Set
   **Preview Camera** to **Left Eye** and **Field of View** to **90°**. Clicks then land where the mouse points (by
   default they land a little to its left), and every button fits in the window.

The emulator turns your PC's mouse and keys into a PICO controller. Click once in the view first; until then it can
ignore the Space bar.

| To do this | In the emulator window |
| --- | --- |
| Point | Move the mouse |
| Pull the trigger (press a button, grab, drag) | Left click; hold it to grab and drag |
| **A** = Next | **Delete** key |
| **B** = Back | **Space** bar. While you type an answer or take a test, it doesn't leave: point at **Back** on the panel instead (**End here** in **Teach the class**) |
| Walk | **W A S D** |
| Turn your head | Drag with the right mouse button |
| Type maths | Click the keys of the on-screen keypad. The emulator doesn't pass typing on your PC keyboard to the app |

## 2. Install the app

1. Download `FeelTheMath.apk` from the latest release of this repository.
2. Install and launch it:
   ```
   adb install -r FeelTheMath.apk
   adb shell monkey -p com.bofadesium.feelthemath -c android.intent.category.LAUNCHER 1
   ```
   or open **Feel the Math** from the emulator's app library.

## 3. Walk through the lesson

The app opens on a menu board at the front of a lecture hall. Point at **Calculus in your body** and pull the trigger
(click). The tip of the chalk marks the spot you point at.
A panel on your left shows what to do in each step; the **Next** button turns green when you've done it. When you go to
another step, the page you were on slides to the chalkboard on your right, and the one before it moves up above that.
Turn your head (drag with the right mouse button) to read them, and to see the rows of desks and the windows.

| Step | What to do | What you should see |
| --- | --- | --- |
| Welcome | Press **Next** on the panel (or A) | The controls |
| Speed is a slope | Walk toward the board (hold W), stop, walk back (hold S); on a controller, the left stick | Top graph draws your distance live; the orange tangent tilts with your speed; bottom graph plots the speed |
| The slope at a point | Hold the trigger on the top graph and drag left / right (or right stick) | Tangent line and rise/run triangle follow the point; the slope curve is drawn below; at 70% explored the true derivative appears for comparison |
| Blocks become an integral | Pull the trigger (or right stick up) to split the blocks | Blocks stack up under the curve; the total area list on the right closes in on the true area |
| Spin a curve into a solid | Point at the curve in front of you, hold the trigger and drag up / down (or right stick) | The curve rolls around the white axis and sweeps a purple solid; volume so far fills toward the full solid |
| Check yourself (after each of the four steps above) | Point at an answer and pull the trigger. In the flat-tangent check, point at the curve itself | A wrong answer explains why and greys out; the right one turns green with the reason, and the readout says how many tries it took |
| What you just felt | Press Finish | Back to the menu |

## 4. Lines in your hands, and the Pre-calculus course

Press **Lines in your hands** on the menu. It goes from the slope of a ramp to the slope at a single point,
which is where calculus begins.

| Step | What to do | What you should see |
| --- | --- | --- |
| Build a ramp | Hold the trigger on a yellow end of the line and drag it, until the slope is 2, then -1/2, then 0 | The board counts rise and run. A ramp in front of it tilts the same way, and the ball rolls faster the steeper it is |
| Ride the slope | Predict which slope is faster, then press the three **Ride slope** buttons. Drag down with the right mouse button to see the track and the ball ahead of you. **Space** (B) stops a ride. **Mode: ride in the car** changes to watching from the side | The lecture hall makes way for a track, and the car follows the ball down. The dashboard shows how far down and across you've come, and your speed. Slope 2 is faster than -1/2, and slope 0 goes nowhere. From the side, slope 2 rises to the right, as it does on a graph |
| Dial in the line | Drag the sliders for m and b until the line goes through both stars, three times | The line tilts and slides, and its equation changes with it |
| Walk the graph | Walk to the start distance (**W** and **S**), click, and after 3, 2, 1 follow the pale line: walk away, stand still, walk back. Short taps on the keys keep you slow enough | A blue line draws your distance. Each part then says **Matched** or **Missed**, with your speed and the one to match |
| Secant on a hill | Drag P and Q to the same height, more than 1 apart, one on each side of the top | The average rate is 0, although the hill climbs and falls in between |
| Squeeze the gap | Hold the trigger on the graph and slide Q to P. Keep holding | The gap shrinks to below 0.01, and the rates in the table settle on 1.20 |
| The hill in 3D | Press **Step inside**. Walk with **W A S D**, click on the hill to drop a ball, and press **Back** on the panel (or **Space**) to return | You stand on the hill, as big as a room. The panel shows your height and the slope, a ball rolls downhill, and you come back to where you stood |

The same steps are part of **Unit 1** in the **Pre-calculus** course: press its tab on the right of the menu. That course
works like Calculus 1 below. Its final exam, the **Calc 1 readiness check**, opens when all six units are mastered and has 18 typed
questions, 3 per unit; 70% passes.

This hasn't been tried on a real headset yet, so nobody has tested how the ride feels.

## 5. The Calculus 1 course (8 units and a final exam)

The right side of the menu has a tab for each course. Press **Calculus 1** to see its **course map**. Unit 1 is open; the
others show a lock until the unit before them is mastered (80% or more on its unit test).

| What to try | What to do | What you should see |
| --- | --- | --- |
| Start a unit | Press **1 Limits and continuity** | An overview, then for each section an idea and worked example, then a practice question |
| Practice | Answer wrong once, then right | A hint after the wrong answer; **Next** stays grey ("Get this right to continue") until you get it right; after 3 misses the answer is shown |
| Type an answer | Click the keys of the keypad on the board, then the button at its bottom right | The **Reads as** line shows how the answer was understood, e.g. `sqrt(x)/2` |
| Speak an answer | Press **Speak** and say, for example, "two x plus three" | The words appear under the answer box while you speak, and after a short pause the formula appears in it: `2x + 3` |
| Speak a bracket | Press **Speak** and say "one over the quantity x plus one" | `1/(x + 1)` |
| Change your mind | Press **Speak**, say something, and press **Check** (**Submit** in a quiz or test) at once | Your words come into the answer box first, so you can check them. Pressing it again grades them |
| Hands-on step | In Unit 1, drag toward x = 1 from both sides | The limit (3) is read off while the dot at x = 1 sits elsewhere |
| Quiz | Answer the 3–4 questions | A score with a **Retake with new questions** button. Quizzes don't affect mastery |
| Unit test | Finish the unit, or press **Test** on the course map to test out | Score out of at least 8. At 80% or more the unit is mastered and the next unit unlocks |
| Course challenge | After all 8 units are mastered (or with **Open every unit** pressed), press **Course challenge: final exam** | 24 typed questions, a 45-minute timer, a question grid to move around (green = answered). Submit shows the score by unit and lets you review missed questions. 70% passes |
| Reset | Press **Reset Calculus 1** twice | Every unit of that course goes back to locked except Unit 1 |

**To skip the locks:** press **Open every unit** at the bottom left of the menu. Every unit, unit test and final exam of
every course, and every topic of story mode, then opens right away, without passing a test first. **Lock units again** undoes it; scores and mastered units stay.

**Speaking** works in the emulator, too: it passes your PC's microphone on. The first time, a window asks whether the app may
use the microphone; press **Allow**. The recognizer is part of the app and works without a network. It is tested with
computer voices only, so please tell us how it does with yours. If it says that no sound comes from the microphone, check that
Windows has one and that it isn't muted. `adb emu avd hostmicoff` keeps the emulator from passing its sound on, and
`adb emu avd hostmicon` turns that back on. In the Unity Editor on Windows, the app uses Windows dictation instead (turn on
online speech recognition in Windows privacy settings).

## 6. The Calculus 2 course (6 units and a final exam)

On the right side of the menu, press the **Calculus 2** tab. The course map switches to its 6
units: Integrals review, Integration techniques, Differential equations, Applying integrals, Parametric & polar, and
Series. It works like Calculus 1, and Unit 1 is open without finishing Calculus 1. The plan is in
[`Assets/FeelTheMath/Scripts/Learning/Calculus 2/LESSON_PLAN.md`](Assets/FeelTheMath/Scripts/Learning/Calculus%202/LESSON_PLAN.md).

| What to try | Where | What to do | What you should see |
| --- | --- | --- | --- |
| Throw it: a parametric path | Unit 5, section 1 | Point on the board to aim (direction = angle, distance = speed) or use the right stick, then pull the trigger | The ball flies along its path with the orange velocity arrow; the readout shows x, y, dx/dt, dy/dt and dy/dx. A note says where it landed and where dy/dt = 0. Next turns green after a basket at x = 9 m, or after 3 throws |
| Add it up: partial sums | Unit 6, section 1 | Pull the trigger (or right stick up) to add terms; stick down removes one | The unit square fills by halves (green); the partial sums of 1/2 + 1/4 + ... close in on 1 while 1 + 1/2 + 1/3 + ... keeps climbing. Done at 12 terms |
| Build sin x from polynomials | Unit 6, section 7 | Pull the trigger (or right stick up) to add a term; point at the graph (or push the right stick left / right) to move the probe | The orange polynomial matches the blue sine curve over a wider stretch each time; the readout compares sin x and P(x) at the probe. Done at 5 terms (degree 9) |
| Course challenge | After all 6 units are mastered, or with **Open every unit** pressed | As in Calculus 1 | 18 typed questions, 3 per unit, 45 minutes, 70% passes |

The other hands-on steps in Calculus 2 (blocks, slope field, walking, spinning a solid) are the Calculus 1 ones. *Time the doses*, in
Unit 6, section 2, is the one from **Real-world math**.

## 7. The student model and smart practice

Every course has a model of its own (Calculus 1's is the best tested), so pass chances and **Smart practice** appear on
each course map. A model starts knowing nothing about you. Answer some questions first (for example, work through part of Unit 1, or
press **Test** on Unit 1).

| What to try | What to do | What you should see |
| --- | --- | --- |
| Pass chance | After answering questions in a unit, go back to the menu | The unit's row on the course map shows **pass NN%** under its status |
| Your skills | Press **Smart practice** (top right of the course map) | One row per open unit: a coloured block per section (orange = not yet, green = solid), "pass NN%", and your three weakest sections |
| Smart practice | Press Next | 10 questions, each from the section the model rates lowest. The panel says why it was picked. Under 50%, the section's idea and worked example come back on the board first (press A for the question) |
| Estimates move | Answer a question | The feedback ends with "Model estimate for this section: 48% -> 61%" (it goes down after a wrong answer) |
| Results | Finish the 10 | How each practised section's estimate moved, and a **10 more questions** button |
| Where you are | Finish a unit | The summary gives the model's pass chance and your two weakest sections |
| Saved | Restart the app | The pass chances are the same (answers are saved on the device) |
| Reset | Press **Reset Calculus 1** twice | The model forgets your answers too |

Logcat shows each update, for example `[FeelTheMath] Model: calc1.u1.s3.q0 wrong (Quiz), calc1.u1.s3 62% -> 55%`.

## 8. The 3D graphing calculator

On the menu, under **Start here**, press **3D graphing calculator**. The board gives way to a
metre-wide cube of 3D space straight ahead, above a tilted console with four graph rows, a keypad, view buttons,
sliders and examples.

| What to try | What to do | What you should see |
| --- | --- | --- |
| A surface | Press the keys `z` `=` `x` `^` `2` `-` `y` `^` `2`, then **Graph** | A blue saddle, cut off cleanly where it leaves the cube, with a darker wire grid. The answer box reads "Reads as: z = x^2 - y^2 (surface)" |
| A curve on the floor | Press the second row (**+ add a graph**), then `y` `=` `sin` `x` `)` and **Graph** | An orange wave lying on the cube's floor grid |
| A curve in space | Press **Helix** under **Try one** | A spiral climbing through the cube |
| A point | In an empty row, press `(` `1` `,` `2` `,` `3` `)` and **Graph** | A small sphere labelled (1.0, 2.0, 3.0) |
| Sliders | Press **Wave**, then **+** and **-** next to `a = 1.00` | The wave gets taller and flatter as a changes |
| Turn the graph | Point at the cube, hold the trigger and drag; or the right stick; or **< Turn**, **Turn >**, **Tilt up**, **Tilt down**, **Spin** | The cube turns; the axis letters x, y, z stay readable |
| Read a surface | Point at a surface | A yellow dot on it, and the readout at the top of the console shows x, y, z and the slope along x and along y |
| Zoom | **Zoom out** / **Zoom in** | The axis ends change (±1 up to ±50) and every graph redraws |
| Mistakes | Press **Clear**, then `x` `^` `2` `+` `y` `^` `2` `+` `z` `^` `2` `=` `9` and **Graph** | No new graph; the message suggests `z = sqrt(9 - x^2 - y^2)` |
| Delete | Press **x** next to a row | That graph disappears |
| Stand on it | Press **Saddle**, then **Step inside**. Walk with **W A S D**, click on the surface to drop a ball, and press **Back** on the panel (or **Space**) to return | The graph is as big as a room, and you stand on it. The panel shows your height and the slope, the arrow points uphill, and the ball rolls down |

Graphs stay until the app closes, so you can leave and come back. In the Unity Editor you can also type on the
keyboard: Enter graphs the line, and Tab presses the button you point at.

## 9. Real-world math

On the menu, press **Real-world math**, then pick a situation.

| Situation | What to do | What you should see |
| --- | --- | --- |
| Walk it | Hold **W** until you reach the green gate, stop, then hold **S** back to the start | Three graphs draw your displacement, velocity and acceleration; the orange and purple arrows point the way each one goes; the four goals turn green |
| Stop the car | Press **Drive**, then lower the speed to 60 km/h and press it again | At 90 km/h the car runs over the crossing; at 60 it stops 3.5 m before it, and **Next** turns green |
| Fold a box | Hold the trigger on the graph and slide to the top of the curve | The sheet and the box change shape; at a cut of about 5.7 cm the tangent is flat |
| Fill a tank | Press **+** a few times, then **Close tap** near the green mark. A negative flow drains | Blocks pile up under the flow while the tank fills. Hold 12 litres (within half a litre) for a second to finish |
| Time the doses | Press **-** next to **one every** until it says 6 h | The peaks level off at 400 mg and the lows at 200 mg, inside the green lines |

## 10. Teach the class

On the menu, press **Teach the class**, then **Derivatives**. The room turns, and you face the students across a lectern.

| What to try | What to do | What you should see |
| --- | --- | --- |
| Explain out loud | Press **Speak** and say, for example, "it is what your speedometer reads at one instant". Pauses are fine | The words appear on the lectern while you speak. Those that carry an idea turn green, "The class got 1 of 4 ideas", and students nod |
| Or type | Press **Keyboard** and type the same with the lectern's keys | The same |
| Or pick sentences | Press **Ready sentences** and pick one or two that explain a derivative (with all four, the class has no questions left) | The picked ones are numbered. Two of the eight are mix-ups, two say nothing |
| The gap | Press **I'm done** | A student raises a hand and asks about something you left out, in a speech bubble |
| Not sure | Press **Back to the source** | The room turns back: the board explains only that idea, with a moving picture |
| Explain again | Press **Explain it again >**, answer, and press **Answer** | A nod and the next question; or "Hmm, I'm still not sure" and the same question again. After three answers they can't follow, the class moves on |
| A mix-up | In **Limits**, pick `A limit is the highest value the function can reach, like a speed limit.`, press **I'm done**, then type `no, it can go past it` and press **Answer** | The student asks whether the graph has to stay below it. Your answer puts it right, and the next question is about an idea |
| The verdict | Go on until nobody asks and press **See how you did >**, or press **End here** | What came across, in your words, and the model's answer to "Do you understand it?", with its estimate before and after |

Optional, with the PC as the students' voice: start `Tools~/ClassVoice/start.ps1` ([how to set it up](Tools~/ClassVoice/README.md)),
then open **Derivatives** again. The class says hello out loud. Press **Speak**, explain, and press **I'm done**: a student
answers to what you said, and the microphone opens for your answer by itself. Stop talking, and the class replies.

This hasn't been tried on a real headset yet.

## 11. Optional: run the tests

```
dotnet test "Tools~/MathsTests"
```

Expected: 753 tests pass. They cover the math (derivatives, Riemann sums, Simpson's rule, volumes of revolution,
speed and acceleration from samples, the real-world situations, the slope ride), the 3D graph reader, its surfaces and how you walk and balls roll on them, the answer checker (typed and spoken maths), how the app hands sound to its speech recognizer and unpacks
its model, the mastery rules, and every question in all three courses. Each typed answer key is checked against its own answer, and over 80 answers in each
calculus course and 33 in Pre-calculus are verified numerically. The student-model
tests check that the C# model gives the same numbers as the Python one it was trained with, that right answers raise
an estimate and wrong ones lower it, that saved answers rebuild the same estimates, and that smart practice goes for
your weakest section.

129 more tests need Unity 6000.3.30f1 (**Window > General > Test Runner > EditMode**, which also lists 4 of Sunny
Backyard, the other game in this repository: 886 in all). They open every step
of every lesson and check that text stays on its panel and clear of other text, that curves face you, and that the
keypad can type each kind of graph and every answer. Thirteen of them check the lecture hall: that desks and boards stand
outside the area you can walk in, that the light turns with the room, that writing stands out from the board, that the
chalk touches the point you aim at, and that kept pages are readable, blank during tests, and slide without running into
each other. Fifteen more cover the Pre-calculus lessons: the ride, walking on a graph and coming back to where you
stood, that the signs out there face you, that you can see everything in the emulator's window, which answers count,
*Squeeze the gap*, *Walk the graph*, the menu's tabs and the text on the board. Seven open the phone version: its text must fit,
nothing may ask for a trigger or a controller, **Zoom to keys** must show every key, and the left column and the view must be
back in place after the 3D grapher and after a walk.

## 11. Story mode

On the menu, press **Story mode**. The board shows nine courses in three difficulties, and a dark little observatory stands on
the bench below it.

| What to try | What to do | What you should see |
| --- | --- | --- |
| Open a topic | Press **Pre-calculus**, then **1. Lines and rate of change** | A scene of the story, the lessons on the left, three exams on the right, and five yellow dots: your passes |
| Study | Press **1. Slope: rise over run**, then **Next** (**Delete** key) | The idea, then practice. A right answer adds 10 credits. The line at the bottom shows them and the study time left |
| Buy a hint | With 30 credits, press **Hint: 30 credits** | How the question is done, with the answer left out |
| Multiple choice | On the topic's page, press **Multiple choice**, then **Begin** | 10 questions, marked when you press **Hand in**. A hint crosses out a wrong answer |
| Fail an exam | Press **Hand in** twice without answering | "Not yet.", what the right answers were, and one pass less |
| Run out of passes | Fail with no pass left | The topic starts over: its exams are open again, with new passes. The credits stay |
| Short answers | Press **Short answers**, then **Begin** | The keypad, or **Speak** |
| Verbal exam | Press **Verbal exam**, then **Begin** | The room turns, and the class asks. Press **Speak**, or **Keyboard** and type, then **Answer**. The class asks once about what is missing |
| Next topic | Pass all three | Topic 2 opens. With the last topic of a course, its part of the observatory lights up |
| Doodle | Press **Doodle board** on the map, or **Doodle break** on a topic's page; hold the trigger and draw | A line under the chalk. Try **Mirror** twice for a snowflake |
| Learn with Quill | On a topic's page, press **Learn with Quill**, then **Teach me properly** | 5 questions, one at a time. Then a skill map with a level from 0 to 5 for each skill, and towers on the bench |
| A wrong answer there | Press **Go on** and answer wrong | "Are you sure?" with another answer, or a simpler question. The solution comes only after that, and then another question about the same idea |
| A level | Answer two questions about one skill right, without help | The level goes up, and a block grows on that skill's tower |
| Leave and come back | Press **Back**, then **Learn with Quill** again | Your skill map, as you left it |
| Quill with the student model | In any course (Calculus 1 has the best-tested model), open a topic's **Learn with Quill** and finish the 5 questions | The skills that weren't asked about start where the model puts them (the page after the placement says so). The skill map shows **model NN%** beside each level |
| An estimate moves | Answer a question | The page after it ends with "Student model, "...": 48% to 61%." A right answer right after an explanation moves it less |
| Reviews with the model | After some levels of 3 or more, keep answering | Every fourth question a skill from before, the one that waited longest, as by the rules alone (the model's reviews are off: `TutorSession.ModelPicksReviews`) |
| A 4 held back | Answer right until a skill would reach 4, with wrong answers to it before (in the lesson or the exams) | "The student model isn't sure yet that you can do it on your own: 57%, and a 4 takes 60%", and one more question before the 4 |
| Before the final | Bring every skill to the goal | The map gives the model's chance to pass the final. Under 50% there is a **Once more first** button, for the weakest skill. If a right answer there leaves the chance as it was, the map says what it did raise and why the chance stayed |
| After 50 minutes | Keep studying, then press **Next** | The doodle board. **Go on >** leads to the page after the one you were on |
| Start again | Press **Start the story over** twice | Credits, grades and passes are as in the beginning. The free courses keep their progress |

Leaving an exam early records nothing. The study clock stands still during exams.

## 12. On an Android phone

Install `FeelTheMath-phone.apk` (see [Build from source](README.md#on-an-android-phone-without-a-headset)) on a phone with Android 10 or
newer and hold it sideways. It has its own icon beside the PICO app's.

| Try | Do | Expected |
| --- | --- | --- |
| Menu | Tap a lesson | It opens: its text on the left, the board on the right |
| Tangent | Drag the point on the curve with one finger | The tangent and its slope follow the finger |
| Look around | Pinch, then drag with two fingers; tap **Fit** | The picture zooms and turns; **Fit** shows the whole lesson again |
| Typing | In a practice question, tap **Zoom to keys** | The keypad fills the picture; a tap types one key |
| Walking | Open *Walk it*, push the round stick up | You walk toward the board, and your graph is drawn |
| 3D grapher | Open it from the menu, tap an example, drag the graph | The keypad and your graphs are on the left; the graph turns with your finger |
| Typing a graph | There, tap **Zoom to keys** | The keys get larger and the graph stays beside them |
| Riding | *Ride the slope*, then **Back** at the top left | You ride, and **Back** ends the ride |
| Going back | Android's Back button or gesture in a lesson | One page back, and from the first page to the menu |
| Leaving | Android's Back button or gesture on the menu | The app closes |
